// A finished model as plain data, and the step that makes scene objects out of it.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.Art
{
    internal sealed class Bone { public string Name; public int Parent = -1; public Vector3 Pos; public Quaternion Rot = Quaternion.identity; }   // place in the model

    internal sealed class Model
    {
        public string Name;
        public Kit Kit;                              // null = an empty place
        public Vector3 Pos;
        public Quaternion Rot = Quaternion.identity;
        public bool Off;                             // made, but switched off
        public readonly List<Model> Kids = new List<Model>();
        public List<Bone> Bones;                     // null = does not bend
        public Action<GameObject> After;             // last step in the scene: text, movement
        public string Under;                         // name of a bone of the parent that carries this child

        Mesh mesh;
        Material[] materials;

        public Model(string name, Kit kit = null) { Name = name; Kit = kit; }

        public Model Add(Model kid, Vector3 pos = default, Vector3 euler = default) { kid.Pos = pos; kid.Rot = Quaternion.Euler(euler); Kids.Add(kid); return kid; }
        public Model Spot(string name, Vector3 pos, Vector3 euler = default) => Add(new Model(name), pos, euler);

        public int Triangles { get { int t = Kit == null ? 0 : Kit.Triangles; foreach (var k in Kids) t += k.Triangles; return t; } }

        // ---- in the scene, main thread only ----

        public GameObject Make(Transform parent, Materials look)
        {
            var go = new GameObject(Name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Pos;
            go.transform.localRotation = Rot;
            Transform[] bones = null;
            if (Bones != null)
            {
                bones = new Transform[Bones.Count];
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i] = new GameObject(Bones[i].Name).transform;
                    bones[i].SetParent(Bones[i].Parent < 0 ? go.transform : bones[Bones[i].Parent], false);
                }
                for (int i = 0; i < bones.Length; i++)
                {
                    var b = Bones[i];
                    if (b.Parent < 0) { bones[i].localPosition = b.Pos; bones[i].localRotation = b.Rot; continue; }
                    var up = Bones[b.Parent]; var back = Quaternion.Inverse(up.Rot);
                    bones[i].localPosition = back * (b.Pos - up.Pos); bones[i].localRotation = back * b.Rot;
                }
            }
            if (Kit != null && Kit.Pos.Count > 0)
            {
                if (mesh == null) Build(look);
                Renderer r;
                if (bones == null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    r = go.AddComponent<MeshRenderer>();
                }
                else
                {
                    var s = go.AddComponent<SkinnedMeshRenderer>();
                    s.bones = bones; s.sharedMesh = mesh; s.localBounds = mesh.bounds; s.updateWhenOffscreen = false;
                    s.quality = SkinQuality.Bone4;
                    r = s;
                }
                r.sharedMaterials = materials;
                bool solid = Kit.Tris[0].Count > 0;
                r.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = solid;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            }
            foreach (var k in Kids)
            {
                Transform holder = go.transform;
                if (k.Under != null) for (int i = 0; i < bones.Length; i++) if (Bones[i].Name == k.Under) holder = bones[i];
                k.Make(holder, look);
            }
            After?.Invoke(go);
            if (Off) go.SetActive(false);
            return go;
        }

        void Build(Materials look)
        {
            mesh = new Mesh { name = Name, hideFlags = HideFlags.DontSave };
            if (Kit.Pos.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(Kit.Pos); mesh.SetNormals(Kit.Nor); mesh.SetColors(Kit.Col); mesh.SetUVs(0, Kit.Uv);
            if (Kit.Unit) { mesh.SetUVs(1, Kit.JointA); mesh.SetUVs(2, Kit.JointB); }
            mesh.SetUVs(3, Kit.Extra);
            var mats = new List<Material>();
            int parts = 0;
            for (int l = 0; l < Kit.Tris.Length; l++) if (Kit.Tris[l].Count > 0) parts++;
            mesh.subMeshCount = parts;
            for (int l = 0, s = 0; l < Kit.Tris.Length; l++)
            {
                if (Kit.Tris[l].Count == 0) continue;
                mesh.SetTriangles(Kit.Tris[l], s++, false);
                mats.Add(l == 0 ? (Kit.Unit ? look.Unit : look.Painted) : l == 1 ? look.Glow : l == 2 ? look.Ghost : l == 3 ? look.Flow : look.Halo);
            }
            mesh.RecalculateBounds();
            if (Kit.Unit) { var b = mesh.bounds; b.Expand(new Vector3(b.size.y, b.size.y * 0.5f, b.size.y)); mesh.bounds = b; }   // room for arms and falling
            if (Bones != null)
            {
                mesh.boneWeights = Kit.Weights.ToArray();
                var bind = new Matrix4x4[Bones.Count];
                for (int i = 0; i < bind.Length; i++) bind[i] = Matrix4x4.TRS(Bones[i].Pos, Bones[i].Rot, Vector3.one).inverse;
                mesh.bindposes = bind;
                var b = mesh.bounds; b.Expand(b.size.magnitude * 0.5f); mesh.bounds = b;
            }
            materials = mats.ToArray();
            // The mesh stays readable: CM.World joins trees of one tile into one mesh.
        }
    }

    internal sealed class Materials
    {
        public readonly Material Painted = New("CMPainted"), Unit = New("CMUnit"), Glow = New("CMGlow"), Ghost = New("CMGlow"), Flow = New("CMGlow"), Halo = New("CMGlow");

        public Materials() { Halo.name = "Halo"; Halo.SetFloat("_Outline", -1); Flow.name = "Flow"; Flow.SetFloat("_Flow", 1); Flow.SetFloat("_FlowSpeed", 0.9f); Ghost.name = "Ghost"; Ghost.SetFloat("_Outline", 1); Ghost.SetColor("_Color", new Color(0.55f, 0.85f, 1f, 0.9f)); }

        static Material New(string file)
        {
            var shader = Resources.Load<Shader>(file);
            return new Material(shader) { name = file, hideFlags = HideFlags.DontSave };
        }
    }
}

namespace CM.Art
{
    /// Moves the parts of one model. Do gets the time in seconds, so a test can show any moment.
    internal sealed class Mover : MonoBehaviour
    {
        public Action<float> Do;
        float time;
        static int count;
        void Awake() => time = Mathf.Repeat(count++ * 3.7f, 10);
        void LateUpdate() { time += Time.deltaTime; Do?.Invoke(time); }

        public static void On(GameObject go, Action<float> step) { go.AddComponent<Mover>().Do = step; step(0); }
    }
}
