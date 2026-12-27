// Everything soft and light in the air: clouds, smoke, mist and beams of light are one mesh (CM/Soft), rain, snow and ash a second one,
// fireflies and dust a third one (CM/Fall). The shaders move them, so the processor only gives a few numbers for each picture.
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal sealed class Air
    {
        readonly LandShape land; readonly Store store;
        readonly GameObject fall, motes; int first = 3;
        static readonly int CloudAtId = Shader.PropertyToID("_CMCloudAt"), CloudLookId = Shader.PropertyToID("_CMCloudLook"), BoxId = Shader.PropertyToID("_CMFallBox"), ManyId = Shader.PropertyToID("_CMFallMany"),
            MotesId = Shader.PropertyToID("_CMMotes"), MoteLookId = Shader.PropertyToID("_CMMoteLook"), MistId = Shader.PropertyToID("_CMMist");

        public Air(LandShape land, Store store)
        {
            this.land = land; this.store = store;
            var m = new MeshBuilder { Rich = true, Precise = true };
            Clouds(m, true); Mist(m); Smoke(m); if (land.Climate.Climate == Climate.DeepForest) Beams(m); Clouds(m, false);
            Everywhere(store.Show(m.ToMesh("Air"), store.Material("CM/Soft"), store.Root, false));
            fall = Everywhere(store.Show(Falling().ToMesh("Falling"), store.Material("CM/Fall"), store.Root, false));
            motes = Everywhere(store.Show(Floating().ToMesh("Motes"), store.Material("CM/Fall", " motes"), store.Root, false));
            fall.SetActive(false); motes.SetActive(false);
        }

        // The shader moves the corners, so Unity may never leave the mesh out because of its old place.
        static GameObject Everywhere(MeshRenderer r) { r.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000); r.receiveShadows = false; return r.gameObject; }

        static void Patch(MeshBuilder m, Vector3 at, Vector3 way, Color c, float kind, float random, Vector4 more)
        {
            m.More = more; int first = m.Points.Count;
            for (int i = 0; i < 4; i++) { m.Pen = new Vector4(i == 0 || i == 3 ? -1 : 1, i < 2 ? -1 : 1, kind, random); m.Corner(at, way, c); }
            m.Triangle(first, first + 2, first + 1); m.Triangle(first, first + 3, first + 2);
        }

        // ---------- clouds ----------

        const int NearClouds = 13, FarClouds = 16;
        const float CloudField = 460;           // near clouds fly in a square of this half width and come back on the other side
        struct Cloud { public Vector3 Pos; public float Size, Shown, Speed; public bool Far, Gone; }
        readonly Cloud[] clouds = new Cloud[NearClouds + FarClouds];
        readonly Vector4[] cloudAt = new Vector4[40], cloudLook = new Vector4[40];
        public int CloudCount => clouds.Length;
        public Vector3 CloudAt(int i) => clouds[i].Pos;
        public float CloudShown(int i) => clouds[i].Shown;

        void Clouds(MeshBuilder m, bool far)
        {
            for (int i = far ? NearClouds : 0; i < (far ? clouds.Length : NearClouds); i++)
            {
                var c = new Cloud { Far = far, Shown = 1 };
                if (far)
                {
                    float a = (i + 0.7f * Noise.Pick(i, 1)) / FarClouds * Mathf.PI * 2, r = Mathf.Lerp(2300, 3900, Noise.Pick(i, 2));
                    c.Pos = new Vector3(128 + Mathf.Cos(a) * r, Mathf.Lerp(520, 1000, Noise.Pick(i, 3)), 128 + Mathf.Sin(a) * r); c.Size = Mathf.Lerp(700, 1500, Noise.Pick(i, 4)); c.Speed = 1.2f;
                }
                else
                {
                    // three lanes beside the middle of the valley more than over it
                    float lane = (i % 4 - 1.5f) * 210 + (Noise.Pick(i, 5) - 0.5f) * 90;
                    c.Pos = new Vector3(128 + ((i * 0.381966f) % 1 * 2 - 1) * CloudField, Mathf.Lerp(62, 88, Noise.Pick(i, 6)), 128 + lane); c.Size = Mathf.Lerp(38, 72, Noise.Pick(i, 7)); c.Speed = Mathf.Lerp(1.8f, 3f, Noise.Pick(i, 8));
                    c.Gone = Noise.Pick(i, 9) > land.Climate.Clouds;
                }
                clouds[i] = c;
                int puffs = far ? 17 : 21;
                for (int k = 0; k < puffs; k++)
                {
                    int seed = i * 61 + k; float t = k / (float)(puffs - 1), x = (t - 0.5f) * 0.92f, heap = Mathf.Sqrt(Mathf.Clamp01(1 - 4 * x * x)) * (0.65f + 0.5f * Noise.Pick(i, k / 4 + 20));
                    var p = new Vector3(x + (Noise.Pick(seed, 1) - 0.5f) * 0.10f, heap * 0.26f * Noise.Pick(seed, 2), (Noise.Pick(seed, 3) - 0.5f) * 0.5f * heap);
                    float turn = i * 1.7f; p = new Vector3(p.x * Mathf.Cos(turn) - p.z * Mathf.Sin(turn), p.y, p.x * Mathf.Sin(turn) + p.z * Mathf.Cos(turn));
                    Patch(m, p, (p + new Vector3(0, 0.02f, 0)).normalized, new Color(1, 1, 1, 1), 0, Noise.Pick(seed, 4), new Vector4(i, Mathf.Lerp(0.13f, 0.24f, Noise.Pick(seed, 5)) * (0.55f + 0.5f * heap), 0, 0.92f));
                }
            }
        }

        void MoveClouds(float dt, IPlayerRig rig)
        {
            Transform head = rig?.Head;
            Vector3 eye = head == null ? Vector3.zero : head.position, look = head == null ? Vector3.down : head.forward;
            bool high = head != null && rig.Scale > 1;
            for (int i = 0; i < clouds.Length; i++)
            {
                ref var c = ref clouds[i];
                c.Pos += Weather.WindWay * (c.Speed * dt);
                float target = 1;
                if (!c.Far)
                {
                    float x = c.Pos.x - 128, z = c.Pos.z - 128;
                    if (x > CloudField) c.Pos.x -= 2 * CloudField;
                    if (z > CloudField) c.Pos.z -= 2 * CloudField;
                    target = c.Gone ? 0 : Mathf.Min(Noise.Step(CloudField, CloudField - 60, Mathf.Abs(x)), Noise.Step(CloudField, CloudField - 60, Mathf.Abs(z)));
                    // A cloud never stands in the giant's face or between his eyes and the ground he looks at: it gets thin there.
                    if (high)
                    {
                        Vector3 to = c.Pos - eye; float body = c.Size * 0.6f, near = Mathf.Sqrt(to.x * to.x + to.z * to.z);
                        if (Mathf.Abs(to.y) < 34) target = Mathf.Min(target, Noise.Step(body, body + 34, near));
                        if (to.y < 0 && look.y < -0.12f)
                        {
                            float along = Vector3.Dot(to, look);
                            if (along > 0)
                            {
                                target = Mathf.Min(target, Noise.Step(0.32f, 0.62f, (to - look * along).magnitude / Mathf.Max(20, along)));
                                // where the line from the eye through the cloud meets the ground: not on the battlefield
                                Vector3 ground = eye + to * (eye.y / Mathf.Max(1, -to.y));
                                target = Mathf.Min(target, Noise.Step(5, 60, LandShape.Outside(ground.x, ground.z)));
                            }
                        }
                    }
                }
                c.Shown = Mathf.MoveTowards(c.Shown, target, dt * 0.7f);
                cloudAt[i] = new Vector4(c.Pos.x, c.Pos.y, c.Pos.z, c.Size); cloudLook[i] = new Vector4(c.Shown, 0, 0, 0);
            }
            Shader.SetGlobalVectorArray(CloudAtId, cloudAt); Shader.SetGlobalVectorArray(CloudLookId, cloudLook);
        }

        // ---------- mist, smoke, beams ----------

        void Mist(MeshBuilder m)
        {
            for (int i = 0; i < 46; i++)
            {
                float x, z;
                if (i < 16 && land.HasRiver) { Vector2 p = land.RiverPoint(land.RiverLength * (0.2f + 0.75f * i / 16f)); x = p.x; z = p.y; }
                else if (i < 22 && land.HasLake) { float a = i * 1.1f; x = land.Lake.X + Mathf.Cos(a) * land.Lake.R * 0.7f; z = land.Lake.Z + Mathf.Sin(a) * land.Lake.R * 0.7f; }
                else { float a = i * 2.39996f, r = 90 + 210 * Noise.Pick(i, 61); x = 128 + Mathf.Cos(a) * r; z = 128 + Mathf.Sin(a) * r; }
                float size = Mathf.Lerp(16, 34, Noise.Pick(i, 62));
                Patch(m, new Vector3(x, Mathf.Max(land.Height(x, z), LandShape.WaterLevel) + size * 0.10f, z), Vector3.up, Color.white, 2, Noise.Pick(i, 63), new Vector4(0, size, 0, 0.36f));
            }
        }

        void Smoke(MeshBuilder m)
        {
            foreach (var from in land.Look.Smoke)
            {
                bool village = from.Id == "village"; const int puffs = 22;
                Color c = village ? MeshBuilder.Hex(0xE8E8EC) : MeshBuilder.Hex(0x5E565E);
                for (int i = 0; i < puffs; i++)
                    Patch(m, new Vector3(from.X, land.Stand(from.X, from.Z) + (village ? 5.0f : 0.8f), from.Z), Vector3.up, c, 1, (i + 0.4f * Noise.Pick(i, 64)) / puffs, new Vector4(village ? 13 : 17, 1.9f * from.Scale, (village ? 15 : 21) * from.Scale, village ? 0.34f : 0.55f));
            }
        }

        // Light that falls through the leaves of the deep forest.
        void Beams(MeshBuilder m)
        {
            for (int i = 0; i < 60; i++)
            {
                float a = i * 2.39996f, r = 6 + 9 * Noise.Pick(i, 66); var wood = land.Data != null && land.Data.Forests.Length > 0 ? land.Data.Forests[i % land.Data.Forests.Length].Area : new Circle(128, 128, 60);
                float x = wood.X + Mathf.Cos(a) * wood.R * r / 15, z = wood.Z + Mathf.Sin(a) * wood.R * r / 15;
                Patch(m, new Vector3(x, land.Height(x, z), z), Vector3.up, Color.white, 3, Noise.Pick(i, 67), new Vector4(0, Mathf.Lerp(0.5f, 1.5f, Noise.Pick(i, 68)), 17, 0.10f));
            }
        }

        // ---------- rain, snow, ash, fireflies ----------

        static MeshBuilder Falling()
        {
            var m = new MeshBuilder { Rich = true, Precise = true };
            for (int i = 0; i < 4200; i++) Patch2(m, new Vector3(Noise.Pick(i, 71), Noise.Pick(i, 72), Noise.Pick(i, 73)), (i * 0.618034f) % 1, 0);
            return m;
        }

        MeshBuilder Floating()
        {
            var m = new MeshBuilder { Rich = true, Precise = true };
            for (int i = 0; i < 640; i++)
            {
                float x = Mathf.Lerp(-30, 286, Noise.Pick(i, 74)), z = Mathf.Lerp(-30, 286, Noise.Pick(i, 75));
                if (i % 5 == 0 && land.Data != null) { float a = i, r = 3 + 12 * Noise.Pick(i, 76); x = land.Data.Shrine.X + Mathf.Cos(a) * r; z = land.Data.Shrine.Z + Mathf.Sin(a) * r; }
                Patch2(m, new Vector3(x, land.Surface(x, z) + 0.5f + 3.2f * Noise.Pick(i, 77), z), (i * 0.618034f) % 1, 1);
            }
            return m;
        }

        static void Patch2(MeshBuilder m, Vector3 at, float random, float kind)
        {
            int first = m.Points.Count;
            for (int i = 0; i < 4; i++) { m.Pen = new Vector4(i == 0 || i == 3 ? -1 : 1, i < 2 ? -1 : 1, random, kind); m.Corner(at, Vector3.up, Color.white); }
            m.Triangle(first, first + 2, first + 1); m.Triangle(first, first + 3, first + 2);
        }

        /// many: x rain, y snow, z ash 0..1, w storm. night 0..1. mist: colour and strength.
        public void Tick(float dt, IPlayerRig rig, Vector4 many, float night, Color mist)
        {
            MoveClouds(dt, rig);
            float scale = rig == null ? 1 : Mathf.Pow(Mathf.Max(1, rig.Scale), 0.85f); Vector3 eye = rig?.Head == null ? Vector3.zero : rig.Head.position;
            bool warm = first > 0; if (warm) first--;      // the graphics card prepares a shader when it is used for the first time: do that now, unseen
            bool falls = many.x + many.y + many.z > 0.01f || warm;
            if (fall.activeSelf != falls) fall.SetActive(falls);
            Shader.SetGlobalVector(BoxId, new Vector4(eye.x, eye.y, eye.z, 16 * scale)); Shader.SetGlobalVector(ManyId, many); Shader.SetGlobalVector(MistId, mist);

            var look = land.Climate; float share = look.MoteKind == 0 ? night : look.MoteKind == 1 ? 0.45f + 0.55f * night : 0.5f; share *= 1 - Mathf.Clamp01(many.x + many.w);
            bool shine = share > 0.02f || warm; if (motes.activeSelf != shine) motes.SetActive(shine);
            Color c = look.Motes.linear * (look.MoteKind == 0 ? 2.2f : Mathf.Lerp(0.8f, 1.8f, night));
            Shader.SetGlobalVector(MotesId, new Vector4(c.r, c.g, c.b, share));
            Shader.SetGlobalVector(MoteLookId, new Vector4(0.035f * Mathf.Pow(rig == null ? 1 : Mathf.Max(1, rig.Scale), 0.72f), 0, look.MoteKind == 1 && night < 0.5f ? 0.3f : 1, look.MoteKind == 1 ? night : 1));
        }
    }
}
