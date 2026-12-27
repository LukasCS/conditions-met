// The hour and the weather: sun and moon, sky, haze, what falls, how wet or white the ground is, the wind of the hero.
// Hours as in ISim.Hour: 0 sunrise, 1 morning, 2 midday, 3 evening, 4 night. Between evening and night the sun goes down first,
// then the moon comes up: shadows never sweep over the land.
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal sealed class Weather
    {
        struct Hour
        {
            public Vector3 Sun; public float Strength; public Color Light, Disc, Top, Middle, Horizon, Haze, AmbientTop, AmbientSide, AmbientGround, Cloud, CloudShade;
            public float HazeFrom, HazeTo, Night, Mist, Glow;
        }
        static Color Rgb(int hex) => ClimateLook.Rgb(hex);
        static Vector3 Towards(float azimuth, float height) => Quaternion.Euler(-height, azimuth, 0) * Vector3.forward;

        static readonly Hour[] Hours =
        {
            new Hour { Sun = Towards(112, 13), Strength = 1.3f, Light = Rgb(0xFFBE78), Disc = Rgb(0xFFE0A0), Top = Rgb(0x4766B4), Middle = Rgb(0xA9A6CC), Horizon = Rgb(0xFFCB96), Haze = Rgb(0xE3B59C),
                AmbientTop = Rgb(0x8D9AD0), AmbientSide = Rgb(0xA9909C), AmbientGround = Rgb(0x5E5A50), Cloud = Rgb(0xFFDDBE), CloudShade = Rgb(0xA48FA8), HazeFrom = 40, HazeTo = 4300, Mist = 1.25f, Glow = 0.55f },
            new Hour { Sun = Towards(138, 40), Strength = 1.2f, Light = Rgb(0xFFF0D2), Disc = Rgb(0xFFF6DC), Top = Rgb(0x2F70C6), Middle = Rgb(0x7FB4E2), Horizon = Rgb(0xCFE4F0), Haze = Rgb(0xAFCBE0),
                AmbientTop = Rgb(0x94B4E4), AmbientSide = Rgb(0x8598AC), AmbientGround = Rgb(0x646A52), Cloud = Rgb(0xFFFDF6), CloudShade = Rgb(0x9FB2CC), HazeFrom = 120, HazeTo = 5400, Mist = 0.7f, Glow = 0.22f },
            new Hour { Sun = Towards(168, 60), Strength = 1.3f, Light = Rgb(0xFFF8E8), Disc = Rgb(0xFFFBF0), Top = Rgb(0x2768C2), Middle = Rgb(0x6FAEE6), Horizon = Rgb(0xC2DEF2), Haze = Rgb(0xA9CAE4),
                AmbientTop = Rgb(0x98B8E6), AmbientSide = Rgb(0x8A9EB2), AmbientGround = Rgb(0x6E7258), Cloud = Rgb(0xFFFFFF), CloudShade = Rgb(0xA6B8CE), HazeFrom = 160, HazeTo = 6000, Mist = 0.4f, Glow = 0.12f },
            new Hour { Sun = Towards(256, 12), Strength = 1.3f, Light = Rgb(0xFFA662), Disc = Rgb(0xFFC27A), Top = Rgb(0x3E4E98), Middle = Rgb(0xA98BB4), Horizon = Rgb(0xFFB273), Haze = Rgb(0xD49A8A),
                AmbientTop = Rgb(0x7C86C4), AmbientSide = Rgb(0xA0828E), AmbientGround = Rgb(0x5C5048), Cloud = Rgb(0xFFC39A), CloudShade = Rgb(0x8A7298), HazeFrom = 40, HazeTo = 4300, Mist = 0.8f, Glow = 0.65f },
            new Hour { Sun = Towards(208, 42), Strength = 0.5f, Light = Rgb(0xA9C2F6), Disc = Color.black, Top = Rgb(0x0A1230), Middle = Rgb(0x16264E), Horizon = Rgb(0x34496F), Haze = Rgb(0x283A5C),
                AmbientTop = Rgb(0x4A609C), AmbientSide = Rgb(0x3C4C74), AmbientGround = Rgb(0x28304A), Cloud = Rgb(0x6A7CA8), CloudShade = Rgb(0x27345A), HazeFrom = 60, HazeTo = 4200, Night = 1, Mist = 1f, Glow = 0.10f }
        };

        readonly Store store; readonly LandShape land;
        Transform mist;
        readonly Light sun;
        readonly Material sky;
        readonly Air air;
        readonly Vector3 moonWay = Towards(208, 42);
        float day = 1, cover;

        // weather: what is wanted and what is there now
        struct Sky { public float Cover, Rain, Snow, Ash, Storm, Fog, White, Wet, Lightning; }
        Sky want, now; WeatherKind kind; float shownFor;
        public WeatherKind Kind => kind;
        public float Rain => now.Rain; public float Snow => now.Snow; public float Fog => now.Fog;

        // what was there before Show, and is put back by Hide
        bool saved;
        Material oldSky; bool oldFog; FogMode oldMode; Color oldFogColour; float oldStart, oldEnd; AmbientMode oldAmbient; SphericalHarmonicsL2 oldProbe; Color oldSkyColour, oldEquator, oldGround;
        Light oldSun; float oldIntensity;

        static readonly int CoverId = Shader.PropertyToID("_CMCover"), HazeId = Shader.PropertyToID("_CMHaze"), CloudLightId = Shader.PropertyToID("_CMCloudLight"), CloudShadeId = Shader.PropertyToID("_CMCloudShade");

        public Weather(LandShape land, Store store)
        {
            this.land = land; this.store = store;
            var go = new GameObject("Sun");
            go.transform.SetParent(store.Root, false);
            sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.86f; sun.shadowBias = 0.4f; sun.shadowNormalBias = 0.6f;
            sky = store.Material("CM/Heaven");
            air = new Air(land, store);
            MakeLeaves(); MakeMist();
        }

        public int CloudCount => air.CloudCount;
        public Vector3 CloudAt(int i) => air.CloudAt(i);
        public float CloudShown(int i) => air.CloudShown(i);

        // ---------- what others ask for ----------

        /// Way to the sun, at night to the moon.
        public Vector3 SunDirection { get; private set; }
        public void SetDay(float hour) { day = Mathf.Clamp(hour, 0, 4); Apply(); }
        public void SetCover(float amount01) { cover = Mathf.Clamp01(amount01); Apply(); }

        /// The weather changes within about four seconds; right after Show it is there at once.
        public void SetWeather(WeatherKind to, float amount01)
        {
            float a = Mathf.Clamp01(amount01); kind = a <= 0 ? WeatherKind.Clear : to; bool cold = land.Climate.Frost > 0.4f; want = default;
            switch (kind)
            {
                case WeatherKind.Rain: want = new Sky { Cover = 0.55f + 0.3f * a, Rain = 0.3f + 0.7f * a, Wet = 0.4f + 0.6f * a, Fog = 0.24f * a, Storm = 0.12f * a }; break;
                case WeatherKind.Snow: want = new Sky { Cover = 0.30f + 0.35f * a, Snow = 0.2f + 0.8f * a, White = 0.55f * a, Fog = 0.30f * a, Storm = 0.12f * a }; break;
                case WeatherKind.Storm: want = new Sky { Cover = 0.85f, Rain = cold ? 0 : 1, Snow = cold ? 1 : 0, White = cold ? 0.6f : 0, Wet = cold ? 0 : 1, Fog = (cold ? 0.62f : 0.36f) * a, Storm = 0.35f + 0.65f * a, Lightning = cold ? 0 : a }; break;
                case WeatherKind.Fog: want = new Sky { Cover = 0.35f * a, Fog = a, Wet = 0.15f * a }; break;
                case WeatherKind.Ash: want = new Sky { Cover = 0.45f * a, Ash = 0.25f + 0.75f * a, Fog = 0.36f * a, Storm = 0.08f }; break;
            }
            if (shownFor < 0.5f) { now = want; Apply(); }
        }

        // ---------- light, sky and haze ----------

        float view = 1, flash;

        public void Apply()
        {
            int i = Mathf.Min(3, (int)day); Hour a = Hours[i], b = Hours[i + 1]; float t = day - i;
            var look = land.Climate;
            Color Mix(Color x, Color y) => Color.Lerp(x, y, t);
            float hidden = 1 - (1 - 0.92f * cover) * (1 - now.Cover * 0.8f), dim = (1 - 0.8f * cover) * (1 - 0.62f * now.Cover);
            Color Dull(Color c, float k) { float g = c.grayscale; return Color.Lerp(c, new Color(g * 0.92f, g * 0.97f, g * 1.05f, 1) * 0.86f, hidden * k); }

            float strength;
            if (i == 3)         // sunset, then moonrise
            {
                bool moon = t >= 0.5f; float k = Mathf.Abs(t - 0.5f) * 2;
                SunDirection = moon ? b.Sun : Towards(256 + 5 * t, Mathf.Lerp(2, 12, k));
                strength = (moon ? b.Strength : a.Strength) * k; sun.color = moon ? b.Light : Color.Lerp(Rgb(0xFF7040), a.Light, k);
            }
            else { SunDirection = Vector3.Slerp(a.Sun, b.Sun, t).normalized; strength = Mathf.Lerp(a.Strength, b.Strength, t); sun.color = Mix(a.Light, b.Light); }
            float night = Mathf.Lerp(a.Night, b.Night, t);
            sun.color *= look.Light;
            sun.transform.rotation = Quaternion.LookRotation(-SunDirection);
            sun.intensity = strength * dim;
            sun.shadowStrength = 0.88f * (1 - 0.6f * hidden);

            Color ashen = new Color(0.62f, 0.58f, 0.60f);
            Color Tone(Color c) => Color.Lerp(c * look.Haze, ashen * c.grayscale * 1.35f, 0.7f * now.Ash);
            Color horizon = Tone(Dull(Mix(a.Horizon, b.Horizon), 0.8f)), haze = Tone(Dull(Mix(a.Haze, b.Haze), 0.8f)), top = Dull(Mix(a.Top, b.Top) * look.SkyTop, 0.75f), middle = Tone(Dull(Mix(a.Middle, b.Middle), 0.8f));
            float thick = Mathf.Clamp01(now.Fog * 1.15f);
            top = Color.Lerp(top, haze, thick * 0.8f); middle = Color.Lerp(middle, haze, thick); horizon = Color.Lerp(horizon, haze, thick);
            sky.SetColor("_Top", top); sky.SetColor("_Middle", middle); sky.SetColor("_Horizon", horizon);
            sky.SetColor("_SunColour", Mix(a.Disc, b.Disc) * ((1 - 0.95f * hidden) * (i == 3 ? Mathf.Clamp01(1 - t * 2) : 1)));
            Vector3 way = i == 3 ? Towards(256 + 5 * t, Mathf.Lerp(12, -9, t * 2)) : SunDirection;
            sky.SetVector("_SunWay", new Vector4(way.x, way.y, way.z, 1)); sky.SetVector("_MoonWay", moonWay);
            sky.SetVector("_Night", new Vector4(night * (1 - 0.95f * hidden) * (1 - thick), look.Aurora, Mathf.Clamp01(look.HighClouds + now.Cover), flash));
            Color cloud = Dull(Mix(a.Cloud, b.Cloud), 0.8f) * (1 - 0.34f * hidden), shade = Dull(Mix(a.CloudShade, b.CloudShade), 0.8f) * (1 - 0.30f * hidden);
            sky.SetColor("_Cloud", cloud);
            Shader.SetGlobalVector(CloudLightId, cloud.linear); Shader.SetGlobalVector(CloudShadeId, shade.linear);

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = haze;
            // In fog the giant sees farther than a man, or he would not find his people
            float far = Mathf.Lerp(a.HazeTo, b.HazeTo, t) * look.HazeReach;
            RenderSettings.fogStartDistance = Mathf.Lerp(Mathf.Lerp(a.HazeFrom, b.HazeFrom, t), 4, Mathf.Clamp01(now.Fog * 2)); RenderSettings.fogEndDistance = far * Mathf.Pow(330 * view / far, now.Fog);
            Color glow = (Mix(a.Light, b.Light) * look.Light).linear;
            Shader.SetGlobalVector(HazeId, new Vector4(glow.r, glow.g, glow.b, Mathf.Lerp(a.Glow, b.Glow, t) * (1 - 0.8f * hidden)));
            mistNow = Color.Lerp(haze, Color.white, 0.25f * (1 - night)).linear; mistNow.a = Mathf.Clamp01(look.Mist * Mathf.Lerp(a.Mist, b.Mist, t) + now.Fog * 0.9f);
            nightNow = night;

            // Light of the sky from above, of the haze from the sides and of the ground from below. Snow throws light back.
            float weak = 1 - 0.22f * hidden, white = Mathf.Max(look.Frost, now.White);
            Color up = Dull(Mix(a.AmbientTop, b.AmbientTop), 0.6f).linear * weak, side = Tone(Dull(Mix(a.AmbientSide, b.AmbientSide), 0.6f)).linear * weak, ground = Color.Lerp(Mix(a.AmbientGround, b.AmbientGround).linear, side, 0.7f * white) * weak;
            if (flash > 0) { Color f = new Color(0.30f, 0.34f, 0.46f) * flash; up += f; side += f * 0.5f; }
            RenderSettings.ambientMode = AmbientMode.Custom;
            RenderSettings.ambientIntensity = 1;
            RenderSettings.ambientProbe = Sphere(up, side, ground);
            if (gustAge > 90) Shader.SetGlobalVector(ShaderNames.Wind, new Vector4(WindWay.x, 0, WindWay.z, Breeze));
            Shader.SetGlobalVector(CoverId, new Vector4(now.White, Mathf.Max(land.Climate.Wet, now.Wet), 0.42f * (1 - hidden) * (1 - 0.5f * night), 0));
        }

        Color mistNow; float nightNow;
        float Breeze => Mathf.Lerp(0.30f, 1, now.Storm);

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
            shownFor = 0;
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
            Shader.SetGlobalVector(CoverId, Vector4.zero); Shader.SetGlobalVector(HazeId, Vector4.zero);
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
            mistMaterial = store.Material(ShaderNames.Glow, " mist");
            mistMaterial.SetColor("_Color", new Color(0.86f, 0.9f, 1f, 1));
            mist = store.Show(m.ToMesh("Mist"), mistMaterial, store.Root, false).transform;
            mist.gameObject.SetActive(false);
        }
        Material mistMaterial;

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

        // ---------- wind of the hero ----------

        public static readonly Vector3 WindWay = new Vector3(0.94f, 0, 0.34f);
        const int LeafCount = 72;
        readonly Vector3[] leafPos = new Vector3[LeafCount], leafSpeed = new Vector3[LeafCount], leafPoints = new Vector3[LeafCount * 3];
        readonly float[] leafLife = new float[LeafCount];
        Mesh leafMesh; GameObject leafObject;
        Vector3 gustAt, gustWay; float gustRadius, gustAge = 99;
        const float GustOut = 0.45f, GustEnd = 2.6f;

        void MakeLeaves()
        {
            var m = new MeshBuilder { Rich = true, Precise = true, Pen = new Vector4(0, 0, -1, 0), More = new Vector4(0.4f, 0, 0, 0) };
            bool white = land.Climate.Frost > 0.4f;
            Color[] colours = white ? new[] { MeshBuilder.Hex(0xEAF0FA), MeshBuilder.Hex(0xFFFFFF), MeshBuilder.Hex(0xD6E2F2), MeshBuilder.Hex(0xF4F6FA) } : new[] { MeshBuilder.Hex(0x9CC060), MeshBuilder.Hex(0xD9B650), MeshBuilder.Hex(0x6FA84A), MeshBuilder.Hex(0xE8E2C8) };
            for (int i = 0; i < LeafCount; i++)
            {
                int k = m.Corner(Vector3.zero, Vector3.up, colours[i % 4]);
                m.Corner(Vector3.zero, Vector3.up, colours[i % 4]); m.Corner(Vector3.zero, Vector3.up, colours[i % 4]);
                m.Triangle(k, k + 1, k + 2);
            }
            leafMesh = m.ToMesh("Leaves"); leafMesh.MarkDynamic();
            leafObject = store.Show(leafMesh, store.Material("CM/Foliage", " leaves"), store.Root, false).gameObject;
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
        }

        void MoveGust(float dt)
        {
            if (gustAge > 90) return;
            gustAge += dt;
            float radius = gustRadius * Mathf.Clamp01(gustAge / GustOut) * (1 - Noise.Step(1.2f, GustEnd, gustAge));
            Shader.SetGlobalVector(ShaderNames.Gust, new Vector4(gustAt.x, gustAt.y, gustAt.z, radius));
            float strength = Mathf.Max(Breeze, Breeze + (1 - Breeze) * (1 - Noise.Step(0.3f, GustEnd, gustAge)));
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
            Shader.SetGlobalVector(ShaderNames.Gust, Vector4.zero); Shader.SetGlobalVector(ShaderNames.Wind, new Vector4(WindWay.x, 0, WindWay.z, Breeze));
        }

        public bool GustActive => gustAge < 90;

        // ---------- each picture ----------

        float flashWait = 7, flashAge = 9; int flashes;
        /// Light of a far flash of lightning, 0..1. It comes and goes softly and never more often than once in 7 seconds: nobody may get a fit from it.
        public float Flash => flash;

        static bool Same(in Sky a, in Sky b) => a.Cover == b.Cover && a.Rain == b.Rain && a.Snow == b.Snow && a.Ash == b.Ash && a.Storm == b.Storm && a.Fog == b.Fog && a.White == b.White && a.Wet == b.Wet && a.Lightning == b.Lightning;
        static float Go(float from, float to, float step) => Mathf.MoveTowards(from, to, step);

        public void Tick(float dt, IPlayerRig rig)
        {
            shownFor += dt;
            bool changed = false;
            if (!Same(now, want))
            {
                float s = dt * 0.26f;
                now = new Sky { Cover = Go(now.Cover, want.Cover, s), Rain = Go(now.Rain, want.Rain, s), Snow = Go(now.Snow, want.Snow, s), Ash = Go(now.Ash, want.Ash, s), Storm = Go(now.Storm, want.Storm, s), Fog = Go(now.Fog, want.Fog, s),
                    White = Go(now.White, want.White, dt * 0.03f), Wet = Go(now.Wet, want.Wet, dt * (want.Wet > now.Wet ? 0.12f : 0.04f)), Lightning = Go(now.Lightning, want.Lightning, s) };
                changed = true;
            }
            float see = 0.6f * Mathf.Pow(Mathf.Max(1, rig == null ? 1 : rig.Scale), 0.26f);
            if (Mathf.Abs(see - view) > 0.01f) { view = see; changed = true; }
            if (now.Lightning > 0.1f || flashAge < 2)
            {
                flashWait -= dt; flashAge += dt;
                if (flashWait <= 0 && now.Lightning > 0.1f) { flashAge = 0; flashWait = 7 + 9 * Noise.Pick(++flashes, 88); }
                float f = flashAge < 0.25f ? Noise.Step(0, 0.25f, flashAge) : 1 - Noise.Step(0.25f, 1.3f, flashAge);
                f *= 0.6f * now.Lightning;
                if (f != flash) { flash = f; changed = true; }
            }
            if (changed) Apply();
            air.Tick(dt, rig, new Vector4(now.Rain, now.Snow, now.Ash, now.Storm), nightNow, mistNow);
            MoveMist(rig); MoveGust(dt);
        }
    }
}
