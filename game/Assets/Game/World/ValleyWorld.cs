// Joins land, water, plants, weather, life and the Fading, and answers where things are.
// Show is slow the first time for a valley (it builds everything) and quick when the same valley is shown again.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal sealed class ValleyWorld : IValleyWorld, IValleyMood, IValleyWeather
    {
        readonly Services services;
        GameObject root;
        Store store;
        string shownId;
        float day = 1, cover, fadingAmount, weatherAmount; WeatherKind weather;

        internal LandShape Land { get; private set; }
        internal Weather Weather { get; private set; }
        internal Fading Fading { get; private set; }
        internal Life Life { get; private set; }
        internal ResourceNodes Nodes { get; private set; }
        internal GameObject Root => root;
        internal float BuildSeconds { get; private set; }
        internal string BuildSteps { get; private set; }        // milliseconds of each step, for the tests

        public ValleyWorld(Services services) { this.services = services; }

        // ---------- IValleyWorld ----------

        public void Show(string valleyId, IValleyMap map)
        {
            if (root != null && shownId == valleyId && SameLand(map))
            {
                Weather.Save();
                root.SetActive(true);
            }
            else
            {
                Hide(); Free();
                Build(valleyId, map);
                Weather.Save();
            }
            Painter.Use(); Rocks.Use(Land);
            Weather.SetDay(day); Weather.SetCover(cover); Weather.SetWeather(weather, weatherAmount); Fading.Set(fadingAmount);
            Weather.Tick(0, services.Rig);
        }

        bool SameLand(IValleyMap map)
        {
            if (ReferenceEquals(map, Land.Map)) return true;
            return LandShape.SameHeights(map, Land.Map);
        }

        void Build(string valleyId, IValleyMap map)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); double before = 0; BuildSteps = "";
            void Step(string name) { double now = clock.Elapsed.TotalMilliseconds; BuildSteps += $"{name} {now - before:0}, "; before = now; }
            shownId = valleyId;
            root = new GameObject("World " + valleyId);
            store = new Store(root.transform);
            Painter.Use(); Step("paint");
            Land = new LandShape(map, valleyId);
            Step("shape"); LandMesh.Build(Land, store); Step("land");
            Waters.Build(Land, store); Step("water");
            var shop = new Workshop();
            Plants.Woods(Land, store, shop);
            Plants.Grass(Land, store, shop);
            Rocks.Build(Land, store, shop);
            Step("rocks"); shop.Run(store); Step("plants and stones");
            Nodes = new ResourceNodes(Land, store, services.Art);
            Life = new Life(Land, store, services.Art); Step("life");
            Weather = new Weather(Land, store); Step("weather");
            Fading = new Fading(Land, store, services.Art); Step("fading");
            root.AddComponent<WorldTicker>().World = this;
#if UNITY_EDITOR
            if (SlowPictures.Wanted) root.AddComponent<SlowPictures>().Watch(services.Art);
#endif
            BuildSeconds = (float)clock.Elapsed.TotalSeconds;
        }

        public void Hide()
        {
            if (root == null || !root.activeSelf) return;
            root.SetActive(false);
            Weather.Restore();
            Fading.ClearGlobals(); Rocks.Clear();
            weather = WeatherKind.Clear; weatherAmount = 0;
        }

        void Free()
        {
            if (root == null) return;
            store.Free();
            Store.Destroy(root);
            root = null;
        }

        public Vector3 ToWorld(V2 p) => new Vector3(p.X, Land == null ? 0 : Land.Stand(p.X, p.Z), p.Z);
        public V2 ToSim(Vector3 world) => new V2(world.x, world.z);

        /// Hits the ground, the bridge or the water, also outside the play area and on the mountains.
        public bool RayToGround(Ray ray, out Vector3 point)
        {
            point = default;
            if (Land == null) return false;
            Vector3 o = ray.origin, d = ray.direction;
            float t = 0, last = 0;
            for (int i = 0; i < 400 && t < 6000; i++)
            {
                Vector3 p = o + d * t;
                if (p.y > LandShape.Highest && d.y >= 0) return false;
                float over = p.y - Land.Surface(p.x, p.z);
                if (over <= 0)
                {
                    float a = last, b = t;                              // the ground lies between the last two steps
                    for (int k = 0; k < 14 && b - a > 0.002f; k++)
                    {
                        float m = (a + b) / 2;
                        Vector3 q = o + d * m;
                        if (q.y > Land.Surface(q.x, q.z)) a = m; else b = m;
                    }
                    p = o + d * b;
                    point = new Vector3(p.x, Land.Surface(p.x, p.z), p.z);
                    return true;
                }
                last = t;
                t += Mathf.Max(0.12f + t * 0.0015f, over * 0.4f);
            }
            return false;
        }

        // ---------- IValleyMood ----------

        public void SetNodes(IReadOnlyList<NodeState> nodes) { if (Nodes == null) return; Nodes.Look(services.Rig.Head.position); Nodes.Set(nodes); }
        public void SetHour(float hour01) => SetDay(Mathf.Clamp01(hour01));
        public void SetDay(float hour) { day = hour; if (Shown) Weather.SetDay(hour); }
        public void SetWeather(WeatherKind kind, float amount01) { weather = kind; weatherAmount = amount01; if (Shown) Weather.SetWeather(kind, amount01); }
        public void SetSunCover(float amount01) { cover = amount01; if (Shown) Weather.SetCover(amount01); }
        public void SetFading(float amount01) { fadingAmount = amount01; if (Shown) Fading.Set(amount01); }

        public void StartColourWave(Vector3 from)
        {
            fadingAmount = 0;       // a later Show starts without the grey line
            if (Shown) Fading.StartWave(from);
        }

        public void Gust(Vector3 origin, Vector3 direction, float radius)
        {
            if (!Shown) return;
            Weather.Gust(origin, direction.sqrMagnitude > 0 ? direction.normalized : Vector3.up, radius);
            Life.Startle(origin, radius);
        }

        bool Shown => root != null && root.activeSelf;

        internal void Tick(float dt)
        {
            if (!Shown) return;
            Weather.Tick(dt, services.Rig);
            Life.Tick(dt, services.Rig);
            Fading.Tick(dt);
            Nodes.Look(services.Rig.Head.position); Nodes.Tick(dt);
        }
    }

    internal sealed class WorldTicker : MonoBehaviour
    {
        public ValleyWorld World;
        void Update() { World?.Tick(Time.deltaTime); }
    }
}
