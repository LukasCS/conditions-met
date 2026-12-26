// Sun, sky, haze, clouds, smoke and wind.
using CM.Contracts;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal sealed class Weather
    {
        // ---------- one look for sunrise, one for the morning ----------
        struct Hour
        {
            public Vector3 Sun; public float Strength; public Color Light, Disc, Top, Horizon, Haze, AmbientTop, AmbientSide, AmbientGround, Cloud;
            public float HazeFrom, HazeTo;
        }
        static Color Rgb(int hex) => new Color((hex >> 16 & 255) / 255f, (hex >> 8 & 255) / 255f, (hex & 255) / 255f);
        static Vector3 Towards(float azimuth, float height) => Quaternion.Euler(-height, azimuth, 0) * Vector3.forward;

        static readonly Hour Sunrise = new Hour
        {
            Sun = Towards(112, 13), Strength = 1.25f, Light = Rgb(0xFFBE78), Disc = Rgb(0xFFE0A0), Top = Rgb(0x4C6DB4), Horizon = Rgb(0xFFCB96), Haze = Rgb(0xE9B79A),
            AmbientTop = Rgb(0x8D9AD0), AmbientSide = Rgb(0xA9909C), AmbientGround = Rgb(0x5E5A50), Cloud = Rgb(0xFFE3CC), HazeFrom = 60, HazeTo = 4300
        };
        static readonly Hour Morning = new Hour
        {
            Sun = Towards(138, 40), Strength = 1.05f, Light = Rgb(0xFFF0D2), Disc = Rgb(0xFFF6DC), Top = Rgb(0x3D7CCB), Horizon = Rgb(0xCFE4F0), Haze = Rgb(0xB4CFE2),
            AmbientTop = Rgb(0x9DBBE6), AmbientSide = Rgb(0x8FA0AE), AmbientGround = Rgb(0x6C7258), Cloud = Color.white, HazeFrom = 150, HazeTo = 5600
        };

        readonly Store store; readonly LandShape land; readonly IArt art;
        Transform mist;
        readonly Light sun;
        readonly Material sky;
        float hour = 1, cover;

        // what was there before Show, and is put back by Hide
        bool saved;
        Material oldSky; bool oldFog; FogMode oldMode; Color oldFogColour; float oldStart, oldEnd; AmbientMode oldAmbient; SphericalHarmonicsL2 oldProbe; Color oldSkyColour, oldEquator, oldGround;
        Light oldSun; float oldIntensity;

        public Weather(LandShape land, Store store, IArt art)
        {
            this.land = land; this.store = store; this.art = art;
            var go = new GameObject("Sun");
            go.transform.SetParent(store.Root, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.86f; sun.shadowBias = 0.4f; sun.shadowNormalBias = 0.6f;
            sky = store.Material(ShaderNames.Sky);
            MakeClouds(); MakeSmoke(); MakeLeaves(); MakeMist();
        }

        // ---------- hour ----------

        public Vector3 SunDirection { get; private set; }

        public void SetHour(float hour01) { hour = Mathf.Clamp01(hour01); Apply(); }
        public void SetCover(float amount01) { cover = Mathf.Clamp01(amount01); Apply(); }

        public void Apply()
        {
            Hour a = Sunrise, b = Morning;
            float t = hour, dim = 1 - 0.8f * cover;
            Color Mix(Color x, Color y) => Color.Lerp(x, y, t);
            Color Dull(Color c, float k) { float g = c.grayscale; return Color.Lerp(c, new Color(g * 0.92f, g * 0.97f, g * 1.05f, 1) * 0.8f, cover * k); }

            SunDirection = Vector3.Slerp(a.Sun, b.Sun, t).normalized;
            sun.transform.rotation = Quaternion.LookRotation(-SunDirection);
            sun.color = Mix(a.Light, b.Light);
            sun.intensity = Mathf.Lerp(a.Strength, b.Strength, t) * dim;
            sun.shadowStrength = 0.86f * (1 - 0.5f * cover);

            Color horizon = Dull(Mix(a.Horizon, b.Horizon), 0.75f), haze = Dull(Mix(a.Haze, b.Haze), 0.75f);
            sky.SetColor("_TopColor", Dull(Mix(a.Top, b.Top), 0.55f));
            sky.SetColor("_HorizonColor", horizon);
            sky.SetColor("_GroundColor", haze);
            sky.SetColor("_SunColor", Mix(a.Disc, b.Disc) * (1 - 0.9f * cover));
            sky.SetVector("_SunDirection", SunDirection);

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            RenderSettings.fogStartDistance = Mathf.Lerp(a.HazeFrom, b.HazeFrom, t); RenderSettings.fogEndDistance = Mathf.Lerp(a.HazeTo, b.HazeTo, t);

            // Light of the sky from above, of the haze from the sides and of the grass from below.
            float weak = 1 - 0.25f * cover;
            Color top = Dull(Mix(a.AmbientTop, b.AmbientTop), 0.6f).linear * weak, side = Dull(Mix(a.AmbientSide, b.AmbientSide), 0.6f).linear * weak, ground = Mix(a.AmbientGround, b.AmbientGround).linear * weak;
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientIntensity = 1;
            RenderSettings.ambientProbe = Sphere(top, side, ground);
            Shader.SetGlobalVector(ShaderNames.Wind, new Vector4(WindWay.x, 0, WindWay.z, 0.35f));

            Color cloud = Mix(a.Cloud, b.Cloud) * (1 - 0.22f * cover);
            cloud.a = 1;
            foreach (var c in clouds) ShaderNames.SetLook(c.Shape.gameObject, 0, 0, cloud);
        }

        // top + side + ground as spherical harmonics: value of the normal n is close to side, moved to top or ground by n.y.
        static SphericalHarmonicsL2 Sphere(Color top, Color side, Color ground)
        {
            var sh = new SphericalHarmonicsL2();
            for (int c = 0; c < 3; c++)
            {
                float t = top[c], s = side[c], g = ground[c];
                // f(y) = s + (t - g) / 2 * y + ((t + g) / 2 - s) * y * y, written in the order that Unity expects (constant, y, 3 z z - 1 ...)
                float linear = (t - g) * 0.5f, square = (t + g) * 0.5f - s;
                // y * y = 1/3 - (3 z z - 1) / 6 - (x x - y y) / 2
                sh[c, 0] = s + square / 3f;
                sh[c, 1] = linear;
                sh[c, 6] = -square / 6f;
                sh[c, 8] = -square / 2f;
            }
            return sh;
        }

        public void Save()
        {
            if (saved) return;
            saved = true;
            oldSky = RenderSettings.skybox; oldFog = RenderSettings.fog; oldMode = RenderSettings.fogMode; oldFogColour = RenderSettings.fogColor;
            oldStart = RenderSettings.fogStartDistance; oldEnd = RenderSettings.fogEndDistance; oldAmbient = RenderSettings.ambientMode; oldProbe = RenderSettings.ambientProbe;
            oldSkyColour = RenderSettings.ambientSkyColor; oldEquator = RenderSettings.ambientEquatorColor; oldGround = RenderSettings.ambientGroundColor;
            oldSun = RenderSettings.sun; oldIntensity = RenderSettings.ambientIntensity;
        }

        public void Restore()
        {
            if (!saved) return;
            saved = false;
            RenderSettings.skybox = oldSky; RenderSettings.fog = oldFog; RenderSettings.fogMode = oldMode; RenderSettings.fogColor = oldFogColour;
            RenderSettings.fogStartDistance = oldStart; RenderSettings.fogEndDistance = oldEnd; RenderSettings.ambientMode = oldAmbient; RenderSettings.ambientProbe = oldProbe;
            RenderSettings.ambientSkyColor = oldSkyColour; RenderSettings.ambientEquatorColor = oldEquator; RenderSettings.ambientGroundColor = oldGround;
            RenderSettings.sun = oldSun; RenderSettings.ambientIntensity = oldIntensity;
        }

        // ---------- clouds ----------

        public static readonly Vector3 WindWay = new Vector3(0.94f, 0, 0.34f);
        const int NearClouds = 13, FarClouds = 16;
        const float CloudField = 460;           // near clouds fly in a square of this half width and come back on the other side

        sealed class Cloud { public Transform Shape; public Vector3 Pos; public float Size, Shown = 1, Speed; public bool Far; }
        Cloud[] clouds = System.Array.Empty<Cloud>();
        public int CloudCount => clouds.Length;
        public Vector3 CloudAt(int i) => clouds[i].Shape.position;
        public float CloudShown(int i) => clouds[i].Shown;

        void MakeClouds()
        {
            var parent = store.Group("Clouds");
            clouds = new Cloud[NearClouds + FarClouds];
            for (int i = 0; i < clouds.Length; i++)
            {
                bool far = i >= NearClouds;
                var shape = art.Create("nature.cloud", parent).transform;
                Bounds b = SizeOf(shape);
                float wide = Mathf.Max(0.1f, b.size.x, b.size.z);
                var c = clouds[i] = new Cloud { Shape = shape, Far = far };
                if (far)
                {
                    float a = (i + 0.7f * Noise.Pick(i, 1)) / FarClouds * Mathf.PI * 2, r = Mathf.Lerp(2300, 3900, Noise.Pick(i, 2));
                    c.Pos = new Vector3(128 + Mathf.Cos(a) * r, Mathf.Lerp(470, 980, Noise.Pick(i, 3)), 128 + Mathf.Sin(a) * r);
                    c.Size = Mathf.Lerp(420, 900, Noise.Pick(i, 4)) / wide; c.Speed = 1.2f;
                }
                else
                {
                    // three lanes beside the middle of the valley more than over it
                    float lane = (i % 4 - 1.5f) * 210 + (Noise.Pick(i, 5) - 0.5f) * 90;
                    c.Pos = new Vector3(128 + ((i * 0.381966f) % 1 * 2 - 1) * CloudField, Mathf.Lerp(62, 88, Noise.Pick(i, 6)), 128 + lane);
                    c.Size = Mathf.Lerp(24, 46, Noise.Pick(i, 7)) / wide; c.Speed = Mathf.Lerp(1.8f, 3f, Noise.Pick(i, 8));
                }
                shape.rotation = Quaternion.Euler(0, Noise.Pick(i, 9) * 360, 0);
                foreach (var r in shape.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = far ? ShadowCastingMode.Off : ShadowCastingMode.On;
                Place(c);
            }
        }

        static Bounds SizeOf(Transform thing)
        {
            var renderers = thing.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(Vector3.zero, Vector3.one);
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static void Place(Cloud c)
        {
            c.Shape.position = c.Pos;
            float k = c.Size * Mathf.Max(0.001f, c.Shown);
            c.Shape.localScale = new Vector3(k, k * (c.Far ? 1.1f : 1.3f), k);
        }

        void MoveClouds(float dt, IPlayerRig rig)
        {
            Transform head = rig?.Head;
            Vector3 eye = head == null ? Vector3.zero : head.position, look = head == null ? Vector3.down : head.forward;
            bool high = head != null && rig.Scale > 1;
            foreach (var c in clouds)
            {
                c.Pos += WindWay * (c.Speed * dt);
                float target = 1;
                if (!c.Far)
                {
                    float x = c.Pos.x - 128;
                    float z = c.Pos.z - 128;
                    if (x > CloudField) c.Pos.x -= 2 * CloudField;
                    if (z > CloudField) c.Pos.z -= 2 * CloudField;
                    target = Mathf.Min(Noise.Step(CloudField, CloudField - 60, Mathf.Abs(x)), Noise.Step(CloudField, CloudField - 60, Mathf.Abs(z)));
                    // A cloud never stands in the giant's face or between his eyes and the ground he looks at: it gets thin there.
                    if (high)
                    {
                        Vector3 to = c.Pos - eye;
                        float body = 26, near = new Vector2(to.x, to.z).magnitude;
                        if (Mathf.Abs(to.y) < 30) target = Mathf.Min(target, Noise.Step(body, body + 30, near));
                        if (to.y < 0 && look.y < -0.12f)
                        {
                            float along = Vector3.Dot(to, look);
                            if (along > 0) target = Mathf.Min(target, Noise.Step(0.32f, 0.62f, (to - look * along).magnitude / Mathf.Max(20, along)));
                            // where the line from the eye through the cloud meets the ground: not on the battlefield
                            Vector3 ground = eye + to * (eye.y / Mathf.Max(1, -to.y));
                            if (along > 0) target = Mathf.Min(target, Noise.Step(5, 60, LandShape.Outside(ground.x, ground.z)));
                        }
                    }
                }
                c.Shown = Mathf.MoveTowards(c.Shown, target, dt * 0.7f);
                if (c.Shape.gameObject.activeSelf != c.Shown > 0.02f) c.Shape.gameObject.SetActive(c.Shown > 0.02f);
                Place(c);
            }
        }

        // ---------- mist under the giant ----------

        // He has no legs that could be seen. A soft bright patch lies under him instead (DESIGN.md 4.1, point 5).
        void MakeMist()
        {
            var m = new MeshBuilder();
            const int sides = 32;
            int middle = m.Corner(Vector3.zero, Vector3.up, new Color(1, 1, 1, 0.2f));
            foreach (var (r, a) in new[] { (0.35f, 0.16f), (0.7f, 0.05f), (1f, 0f) })
                for (int i = 0; i < sides; i++) { float w = i * Mathf.PI * 2 / sides; m.Corner(new Vector3(Mathf.Cos(w) * r, 0, Mathf.Sin(w) * r), Vector3.up, new Color(1, 1, 1, a)); }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                m.Triangle(middle, 1 + j, 1 + i);
                for (int k = 0; k < 2; k++) { int a = 1 + k * sides + i, b = 1 + k * sides + j; m.Triangle(a, b, a + sides); m.Triangle(b, b + sides, a + sides); }
            }
            var material = store.Material(ShaderNames.Glow, " mist");
            material.SetColor("_Color", new Color(0.86f, 0.9f, 1f, 1));
            mist = store.Show(m.ToMesh("Mist"), material, store.Root, false).transform;
            mist.gameObject.SetActive(false);
        }

        void MoveMist(IPlayerRig rig)
        {
            bool giant = rig?.Head != null && rig.Scale > 1;
            if (mist.gameObject.activeSelf != giant) mist.gameObject.SetActive(giant);
            if (!giant) return;
            Vector3 eye = rig.Head.position;
            float ground = land.Surface(eye.x, eye.z);
            mist.position = new Vector3(eye.x, ground + 0.12f * (eye.y - ground), eye.z);
            mist.localScale = Vector3.one * (0.42f * rig.Scale);
        }

        // ---------- smoke ----------

        const int PuffsEach = 20;
        sealed class Puff { public Vector3 Foot, Push, Speed, Pos; public float Age, Life, Size; public Vector3[] Shape; public bool Village; }
        Puff[] puffs = System.Array.Empty<Puff>();
        // all puffs of one colour are one mesh, so that smoke costs two draw calls
        sealed class SmokeMesh { public Mesh Mesh; public Vector3[] Points; }
        SmokeMesh villageSmoke, campSmoke;

        void MakeSmoke()
        {
            puffs = new Puff[land.Look.Smoke.Length * PuffsEach];
            for (int i = 0; i < puffs.Length; i++)
            {
                var from = land.Look.Smoke[i / PuffsEach];
                bool village = from.Id == "village";
                float life = village ? 13 : 16;
                puffs[i] = new Puff
                {
                    Foot = new Vector3(from.X, land.Stand(from.X, from.Z) + (village ? 5.2f : 0.8f), from.Z), Village = village,
                    Life = life, Age = (i % PuffsEach + 0.4f * Noise.Pick(i, 1)) / PuffsEach * life, Size = from.Scale * Mathf.Lerp(1.0f, 1.35f, Noise.Pick(i, 2))
                };
            }
            var parent = store.Group("Smoke");
            villageSmoke = OneSmoke(true, Rgb(0xEFF0F4), parent); campSmoke = OneSmoke(false, Rgb(0xB4ACB8), parent);
            MoveSmoke(0);
        }

        SmokeMesh OneSmoke(bool village, Color tint, Transform parent)
        {
            var m = new MeshBuilder();
            for (int i = 0; i < puffs.Length; i++)
            {
                if (puffs[i].Village != village) continue;
                int first = m.Points.Count;
                m.Lump(Vector3.zero, new Vector3(1, 0.9f, 1), new Color(0.83f, 0.84f, 0.88f), Color.white, true, 0.17f, i * 5);
                puffs[i].Shape = m.Points.GetRange(first, m.Points.Count - first).ToArray();
            }
            if (m.Points.Count == 0) return null;
            // Light from above on every puff alike: many puffs look like one column and not like a pile of balls.
            for (int i = 0; i < m.Normals.Count; i++) m.Normals[i] = Vector3.Slerp(m.Normals[i], Vector3.up, 0.7f).normalized;
            var made = new SmokeMesh { Mesh = m.ToMesh("Smoke"), Points = new Vector3[m.Points.Count] };
            made.Mesh.MarkDynamic();
            var material = store.Material(ShaderNames.Painted, village ? " smoke" : " camp smoke");
            material.SetColor(ShaderNames.Tint, tint);
            store.Show(made.Mesh, material, parent, false);
            return made;
        }

        void MoveSmoke(float dt)
        {
            int villagePoint = 0, campPoint = 0;
            Bounds villageBounds = default, campBounds = default;
            for (int i = 0; i < puffs.Length; i++)
            {
                var p = puffs[i];
                p.Age += dt;
                if (p.Age > p.Life) { p.Age -= p.Life; p.Push = p.Speed = Vector3.zero; }
                p.Push += p.Speed * dt; p.Speed *= Mathf.Exp(-1.3f * dt);
                float t = p.Age / p.Life;
                float size = p.Size * Mathf.Lerp(0.5f, 1.5f + 1.3f * Noise.Pick(i, 5), Mathf.Sqrt(t)) * (1 - Noise.Step(0.55f, 1, t));
                Vector3 sway = new Vector3(Mathf.Sin(p.Age * 0.9f + i), 0, Mathf.Cos(p.Age * 0.7f + i * 2)) * (0.5f * t)
                    + new Vector3(Noise.Pick(i, 6) - 0.5f, Noise.Pick(i, 7) - 0.5f, Noise.Pick(i, 8) - 0.5f) * (2.2f * p.Size * Mathf.Sqrt(t));
                p.Pos = p.Foot + Vector3.up * (15 * p.Size * Mathf.Pow(t, 0.8f)) + WindWay * (9 * t * t) + sway + p.Push;
                var points = p.Village ? villageSmoke.Points : campSmoke.Points;
                int at = p.Village ? villagePoint : campPoint;
                var box = new Bounds(p.Pos, Vector3.one * (size * 2.5f));
                if (p.Village) { if (at == 0) villageBounds = box; else villageBounds.Encapsulate(box); villagePoint += p.Shape.Length; }
                else { if (at == 0) campBounds = box; else campBounds.Encapsulate(box); campPoint += p.Shape.Length; }
                for (int k = 0; k < p.Shape.Length; k++) points[at + k] = p.Pos + p.Shape[k] * size;
            }
            Update(villageSmoke, villageBounds); Update(campSmoke, campBounds);
        }

        static void Update(SmokeMesh smoke, Bounds bounds)
        {
            if (smoke == null) return;
            smoke.Mesh.SetVertices(smoke.Points, 0, smoke.Points.Length, MeshUpdateFlags.DontRecalculateBounds);
            smoke.Mesh.bounds = bounds;
        }

        // ---------- wind of the hero ----------

        const int LeafCount = 72;
        readonly Vector3[] leafPos = new Vector3[LeafCount], leafSpeed = new Vector3[LeafCount], leafPoints = new Vector3[LeafCount * 3];
        readonly float[] leafLife = new float[LeafCount];
        Mesh leafMesh; GameObject leafObject;
        Vector3 gustAt, gustWay; float gustRadius, gustAge = 99;
        const float GustOut = 0.45f, GustEnd = 2.6f;

        void MakeLeaves()
        {
            var m = new MeshBuilder();
            Color[] colours = { MeshBuilder.Hex(0x9CC060), MeshBuilder.Hex(0xD9B650), MeshBuilder.Hex(0x6FA84A), MeshBuilder.Hex(0xE8E2C8) };
            for (int i = 0; i < LeafCount; i++)
            {
                int k = m.Corner(Vector3.zero, Vector3.up, colours[i % 4]);
                m.Corner(Vector3.zero, Vector3.up, colours[i % 4]); m.Corner(Vector3.zero, Vector3.up, colours[i % 4]);
                m.Triangle(k, k + 1, k + 2); m.Triangle(k, k + 2, k + 1);
            }
            leafMesh = m.ToMesh("Leaves"); leafMesh.MarkDynamic();
            leafObject = store.Show(leafMesh, store.Material(ShaderNames.Painted), store.Root, false).gameObject;
            leafObject.SetActive(false);
        }

        public void Gust(Vector3 origin, Vector3 direction, float radius)
        {
            gustAt = origin; gustWay = direction; gustRadius = radius; gustAge = 0;
            Vector3 flat = new Vector3(direction.x, 0, direction.z);
            for (int i = 0; i < LeafCount; i++)
            {
                float a = Noise.Pick(i, 21) * Mathf.PI * 2, r = Mathf.Sqrt(Noise.Pick(i, 22)) * radius * 0.7f;
                Vector3 p = origin + flat * (radius * 0.4f) + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                p.y = land.Surface(p.x, p.z) + 0.2f + Noise.Pick(i, 23);
                leafPos[i] = p; leafLife[i] = Mathf.Lerp(1.2f, 3.4f, Noise.Pick(i, 24));
                leafSpeed[i] = direction * Mathf.Lerp(8, 19, Noise.Pick(i, 25)) + Vector3.up * Mathf.Lerp(2, 7, Noise.Pick(i, 26));
            }
            leafObject.SetActive(true);
            foreach (var p in puffs)
            {
                Vector3 to = p.Pos - origin;
                if (new Vector2(to.x, to.z).magnitude < radius + 6) p.Speed += direction * 14;
            }
        }

        void MoveGust(float dt)
        {
            if (gustAge > 90) return;
            gustAge += dt;
            float radius = gustRadius * Mathf.Clamp01(gustAge / GustOut) * (1 - Noise.Step(1.2f, GustEnd, gustAge));
            Shader.SetGlobalVector(ShaderNames.Gust, new Vector4(gustAt.x, gustAt.y, gustAt.z, radius));
            float strength = 0.35f + 0.65f * (1 - Noise.Step(0.3f, GustEnd, gustAge));
            Vector3 way = Vector3.Slerp(gustWay, WindWay, Noise.Step(0.8f, GustEnd, gustAge));
            Shader.SetGlobalVector(ShaderNames.Wind, new Vector4(way.x, way.y, way.z, strength));

            Vector3 low = gustAt, high = gustAt;
            bool any = false;
            for (int i = 0; i < LeafCount; i++)
            {
                leafLife[i] -= dt;
                leafSpeed[i] += (WindWay * 2 - leafSpeed[i]) * Mathf.Min(1, 1.1f * dt) + Vector3.down * (2.4f * dt);
                Vector3 p = leafPos[i] += leafSpeed[i] * dt;
                float size = Mathf.Clamp01(leafLife[i] * 2) * 0.32f, turn = leafLife[i] * 9 + i;
                any |= size > 0;
                Vector3 a = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn * 1.3f) * 0.6f, Mathf.Sin(turn)) * size, b = new Vector3(-a.z, a.y * 0.5f, a.x) * 0.7f;
                leafPoints[i * 3] = p + a; leafPoints[i * 3 + 1] = p - a; leafPoints[i * 3 + 2] = p + b;
                low = Vector3.Min(low, p); high = Vector3.Max(high, p);
            }
            leafMesh.SetVertices(leafPoints, 0, leafPoints.Length, MeshUpdateFlags.DontRecalculateBounds);
            leafMesh.bounds = new Bounds((low + high) / 2, high - low + Vector3.one);
            if (any || gustAge < GustEnd) return;
            gustAge = 99;
            leafObject.SetActive(false);
            Shader.SetGlobalVector(ShaderNames.Gust, Vector4.zero);
        }

        public bool GustActive => gustAge < 90;

        public void Tick(float dt, IPlayerRig rig) { MoveClouds(dt, rig); MoveMist(rig); MoveSmoke(dt); MoveGust(dt); }
    }
}
