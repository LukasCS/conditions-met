// The Fading: the land that has turned to grey glass comes from the north. And the wave of colour that heals it.
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.World
{
    internal sealed class Fading
    {
        const float FarLine = 1500, NearLine = 172;     // z of the grey line at the smallest and the largest amount. The enemy camp lies at z 200
        const int LineParts = 220, RingParts = 120, FlowerCount = 44;
        const float LineFrom = -1500, LineTo = 1750, WaveSeconds = 14;

        readonly LandShape land; readonly Store store; readonly IArt art;
        readonly Mesh lineMesh, ringMesh; readonly GameObject lineObject, ringObject;
        readonly Material lineMaterial, ringMaterial;
        readonly Vector3[] linePoints = new Vector3[(LineParts + 1) * 3], ringPoints = new Vector3[(RingParts + 1) * 3];
        readonly float[] ringGround = new float[RingParts + 1];

        // Splinters of glass are one mesh. CM/Stone lifts each of them out of the ground when the line has passed its foot.
        readonly List<float> feet = new List<float>();
        GameObject splinters;
        // At the edge of the glass (Climate.GlassEdge) the line runs through the play area: amount 0 = its northern border (z 256), 1 = its southern border.
        readonly bool edge;

        Vector3 waveFrom; float waveAge = -1;
        Transform[] flowers; Vector3[] flowerPos;

        bool set, healed; Vector4 last;
        public float Amount { get; private set; }
        public float LineZ { get; private set; }
        public float WaveRadius { get; private set; }

        public Fading(LandShape land, Store store, IArt art)
        {
            this.land = land; this.store = store; this.art = art; edge = land.Climate.Climate == CM.Core.Climate.GlassEdge;
            lineMaterial = store.Material(ShaderNames.Glow, " fading"); ringMaterial = store.Material(ShaderNames.Glow, " wave");
            lineMaterial.SetColor("_Color", new Color(0.62f, 0.72f, 0.86f, 1)); ringMaterial.SetColor("_Color", new Color(1f, 0.82f, 0.42f, 1));
            lineMesh = Ribbon("Grey line", LineParts, 0.75f); ringMesh = Ribbon("Wave", RingParts, 0.85f);
            lineObject = store.Show(lineMesh, lineMaterial, store.Root, false).gameObject;
            ringObject = store.Show(ringMesh, ringMaterial, store.Root, false).gameObject;
            ringObject.SetActive(false);
            Splinters();
            Set(0);
        }

        // Three lines of points: foot, a little higher, top. Bright below, nothing at the top. Seen from both sides.
        static Mesh Ribbon(string name, int parts, float strength)
        {
            var m = new MeshBuilder();
            for (int i = 0; i <= parts; i++)
            {
                m.Corner(Vector3.zero, Vector3.up, new Color(1, 1, 1, strength)); m.Corner(Vector3.zero, Vector3.up, new Color(1, 1, 1, strength * 0.35f)); m.Corner(Vector3.zero, Vector3.up, new Color(1, 1, 1, 0));
                if (i == 0) continue;
                for (int k = 0; k < 2; k++)
                {
                    int a = (i - 1) * 3 + k, b = a + 3;
                    m.Triangle(a, a + 1, b); m.Triangle(b, a + 1, b + 1);
                }
            }
            var mesh = m.ToMesh(name);
            mesh.MarkDynamic();
            return mesh;
        }

        void Splinters()
        {
            var parent = store.Group("Glass");
            var m = MeshBuilder.Stone(Paint.Glass, 4, 0.05f, 0.9f);
            Color low = MeshBuilder.Hex(0x66727E), high = MeshBuilder.Hex(0xDDE8F2);
            void One(float x, float z, float size, int seed)
            {
                float y = land.Height(x, z), turn = Noise.Pick(seed, 4) * 6; feet.Add(z);
                m.More = new Vector4(x, y, z, size * 3.4f);
                for (int k = 0; k < 3; k++)
                {
                    float a = turn + k * 2.1f; var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    m.Prism(new Vector3(x, y - size * 0.4f, z) + o * size * 0.5f, (Vector3.up + o * (0.2f + 0.25f * Noise.Pick(seed, k + 5))).normalized, size * (0.30f - k * 0.05f), size * (2.7f - k * 0.7f), 4 + (seed + k) % 2, low, high, a, 0.45f);
                }
            }
            float z0 = edge ? 262 : NearLine + 40;
            for (int row = 0; z0 < FarLine; row++)
            {
                float gap = Mathf.Lerp(14, 130, Mathf.InverseLerp(180, FarLine, z0)), half = z0 < 330 ? 150 : Mathf.Lerp(260, 1100, Mathf.InverseLerp(330, FarLine, z0));
                for (int i = 0; i < (z0 < 330 ? 26 : 34); i++)
                {
                    int seed = row * 211 + i;
                    float x = 128 + (Noise.Pick(seed, 1) * 2 - 1) * half, z = z0 + (Noise.Pick(seed, 2) - 0.5f) * gap;
                    // no glass in the play area: nobody may stumble over something that is not in the rules
                    if (LandShape.Outside(x, z) < 7 || land.HasRiver && land.RiverDistance(x, z, out _) < 9) continue;
                    One(x, z, Mathf.Lerp(0.6f, 1.6f, Noise.Pick(seed, 3)) * Mathf.Lerp(1.3f, 9, Mathf.InverseLerp(250, FarLine, z0)), seed);
                }
                z0 += gap;
            }
            // Where the glass runs through the play area small needles come out of the ground, not higher than a knee: they stop nobody.
            if (edge) for (int i = 0; i < 520; i++) if (land.RockAt(2 + 252 * Noise.Pick(i, 51), 2 + 252 * Noise.Pick(i, 52)) < 0.02f) One(2 + 252 * Noise.Pick(i, 51), 2 + 252 * Noise.Pick(i, 52), Mathf.Lerp(0.12f, 0.25f, Noise.Pick(i, 53)), i * 7 + 3);
            var material = store.Material("CM/Stone", " glass"); splinters = store.Show(m.ToMesh("Splinters"), material, parent, false).gameObject;
            splinters.SetActive(false);
        }
        /// 0 = no grey line, 1 = it has reached the enemy camp.
        public void Set(float amount01)
        {
            float to = Mathf.Clamp01(amount01);
            // called for every picture while the line comes: nothing to do when nothing moved
            if (to == Amount && waveAge < 0 && set && !healed) { Ash(1); Shader.SetGlobalVector(ShaderNames.Fading, last); return; }
            Amount = to; set = true; healed = false;
            if (waveAge >= 0) EndWave();
            Ash(1);
            if (flowers != null) foreach (var f in flowers) f.gameObject.SetActive(false);     // the old valley, before the victory
            Apply();
        }

        void Ash(float strength)
        {
            Spot camp = land.Look.Camp;
            Shader.SetGlobalVector(ShaderNames.Ash, new Vector4(camp.Pos.X, camp.Pos.Z, camp.Radius, strength));
        }

        void Apply()
        {
            bool there = edge && !healed || Amount > 0.005f;
            LineZ = edge ? 256 * (1 - Amount) : Mathf.Lerp(FarLine, NearLine, Mathf.Pow(Amount, 0.55f));
            float width = edge ? 24 : Mathf.Lerp(26, 220, Mathf.InverseLerp(NearLine, FarLine, LineZ)), strength = edge ? there ? 1 : 0 : Noise.Step(0, 0.12f, Amount);
            last = new Vector4(LineZ, width, strength, 0); Shader.SetGlobalVector(ShaderNames.Fading, last);
            lineObject.SetActive(there); if (splinters.activeSelf != there) splinters.SetActive(there);
            if (!there) return;
            float high = Mathf.Clamp(LineZ * 0.012f, 2.2f, 16) * strength;
            for (int i = 0; i <= LineParts; i++)
            {
                // points are close together near the valley and far apart at the ends
                float t = i / (float)LineParts * 2 - 1, x = 128 + Mathf.Sign(t) * Mathf.Pow(Mathf.Abs(t), 1.7f) * (LineTo - LineFrom) / 2;
                float z = LineZ + (Noise.At(x, LineZ, 37, 5) - 0.5f) * width * 0.5f, y = land.Surface(x, z), up = high * (0.6f + 0.8f * Noise.At(x, z, 19, 6));
                if (waveAge >= 0 && (new Vector2(x, z) - new Vector2(waveFrom.x, waveFrom.z)).sqrMagnitude < WaveRadius * WaveRadius) up = -1;      // healed: under the ground
                linePoints[i * 3] = new Vector3(x, y - 0.2f, z); linePoints[i * 3 + 1] = new Vector3(x, y + up * 0.22f, z); linePoints[i * 3 + 2] = new Vector3(x, y + up, z);
            }
            lineMesh.SetVertices(linePoints);
            lineMesh.bounds = new Bounds(new Vector3(128, 60, LineZ), new Vector3(3400, 500, 400));
        }

        // ---------- victory ----------

        public void StartWave(Vector3 from)
        {
            waveFrom = from; waveAge = 0; WaveRadius = 0;
            ringObject.SetActive(true);
            MakeFlowers();
            Tick(0);
        }

        void MakeFlowers()
        {
            if (flowers == null)
            {
                flowers = new Transform[FlowerCount]; flowerPos = new Vector3[FlowerCount];
                var parent = store.Group("Flowers of the victory");
                for (int i = 0; i < FlowerCount; i++) flowers[i] = art.Create("nature.flowers", parent).transform;
            }
            for (int i = 0; i < FlowerCount; i++)
            {
                float a = i * 2.39996f, r = 7 + 5.4f * Mathf.Sqrt(i) + 3 * Noise.Pick(i, 41);
                Vector3 p = waveFrom + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                p.x = Mathf.Clamp(p.x, 4, LandShape.Area - 4); p.z = Mathf.Clamp(p.z, 4, LandShape.Area - 4);
                if (land.HasRiver && land.RiverDistance(p.x, p.z, out _) < 8) p = waveFrom + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 8;
                p.y = land.Stand(p.x, p.z);
                flowerPos[i] = p;
                flowers[i].SetPositionAndRotation(p, Quaternion.Euler(0, i * 77, 0));
                flowers[i].gameObject.SetActive(false);
            }
        }

        static float RadiusAt(float seconds) => 34 * seconds + 23 * Mathf.Pow(Mathf.Max(0, seconds - 3.5f), 2);

        void MoveWave(float dt)
        {
            waveAge += dt;
            WaveRadius = RadiusAt(waveAge);
            Shader.SetGlobalVector(ShaderNames.ColourWave, new Vector4(waveFrom.x, waveFrom.y, waveFrom.z, WaveRadius));
            for (int i = 0; i < FlowerCount; i++)
            {
                float since = (WaveRadius - Vector3.Distance(flowerPos[i], waveFrom)) / 34;
                if (since <= 0) continue;
                if (!flowers[i].gameObject.activeSelf) flowers[i].gameObject.SetActive(true);
                float t = Mathf.Clamp01(since / 1.1f);
                flowers[i].localScale = Vector3.one * (t * (1.3f - 0.3f * t) * Mathf.Lerp(0.9f, 1.5f, Noise.Pick(i, 43)));
            }
            bool near = WaveRadius < 900;
            if (ringObject.activeSelf != near) ringObject.SetActive(near);
            if (near)
            {
                float high = Mathf.Lerp(3, 16, WaveRadius / 500) * (1 - Noise.Step(500, 900, WaveRadius));
                for (int i = 0; i <= RingParts; i++)
                {
                    float a = i * Mathf.PI * 2 / RingParts, x = waveFrom.x + Mathf.Cos(a) * WaveRadius, z = waveFrom.z + Mathf.Sin(a) * WaveRadius;
                    ringGround[i] = land.Surface(x, z);
                    float y = ringGround[i];
                    ringPoints[i * 3] = new Vector3(x, y - 0.3f, z); ringPoints[i * 3 + 1] = new Vector3(x, y + high * 0.2f, z); ringPoints[i * 3 + 2] = new Vector3(x, y + high, z);
                }
                ringMesh.SetVertices(ringPoints);
                ringMesh.RecalculateBounds();
            }
            // the wave puts the grey line out where it passes
            if (near) Apply(); else if (lineObject.activeSelf) lineObject.SetActive(false);
            if (waveAge >= WaveSeconds) { EndWave(); Amount = 0; healed = true; Ash(0); Apply(); }
        }

        void EndWave()
        {
            waveAge = -1; WaveRadius = 0;
            ringObject.SetActive(false);
            Shader.SetGlobalVector(ShaderNames.ColourWave, Vector4.zero);
        }

        public bool WaveRuns => waveAge >= 0;
        public int SplintersShown { get { int n = 0; if (splinters.activeSelf) foreach (float z in feet) if (z > LineZ + 8) n++; return n; } }

        public void Tick(float dt) { if (waveAge >= 0) MoveWave(dt); }

        public static void ClearGlobals()
        {
            Shader.SetGlobalVector(ShaderNames.Fading, Vector4.zero); Shader.SetGlobalVector(ShaderNames.ColourWave, Vector4.zero); Shader.SetGlobalVector(ShaderNames.Gust, Vector4.zero);
            Shader.SetGlobalVector(ShaderNames.Ash, Vector4.zero);
        }
    }
}
