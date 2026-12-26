// Joins land, water, plants, weather, life and the Fading, and answers where things are.
// Show is slow the first time for a valley (it builds everything) and quick when the same valley is shown again.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.World
{
    internal sealed class ValleyWorld : IValleyWorld, IValleyMood
    {
        readonly Services services;
        GameObject root;
        Store store;
        string shownId;
        float hour = 1, cover, fadingAmount;

        internal LandShape Land { get; private set; }
        internal Weather Weather { get; private set; }
        internal Fading Fading { get; private set; }
        internal Life Life { get; private set; }
        internal ResourceNodes Nodes { get; private set; }
        internal GameObject Root => root;
        internal float BuildSeconds { get; private set; }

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
            Weather.SetHour(hour); Weather.SetCover(cover); Fading.Set(fadingAmount);
            Weather.Tick(0, services.Rig);
        }

        bool SameLand(IValleyMap map)
        {
            if (ReferenceEquals(map, Land.Map)) return true;
            return LandShape.SameHeights(map, Land.Map);
        }

        void Build(string valleyId, IValleyMap map)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            shownId = valleyId;
            root = new GameObject("World " + valleyId);
            store = new Store(root.transform);
            Land = new LandShape(map, ValleyLook.For(valleyId), valleyId);
            LandMesh.Build(Land, store);
            Waters.Build(Land, store);
            Plants.Woods(Land, store);
            Plants.Grass(Land, store);
            Nodes = new ResourceNodes(Land, store, services.Art);
            Life = new Life(Land, store, services.Art);
            Weather = new Weather(Land, store, services.Art);
            Fading = new Fading(Land, store, services.Art);
            root.AddComponent<WorldTicker>().World = this;
            BuildSeconds = (float)clock.Elapsed.TotalSeconds;
        }

        public void Hide()
        {
            if (root == null || !root.activeSelf) return;
            root.SetActive(false);
            Weather.Restore();
            Fading.ClearGlobals();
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

        public void SetNodes(IReadOnlyList<NodeState> nodes) { Nodes?.Set(nodes); }
        public void SetHour(float hour01) { hour = hour01; if (Shown) Weather.SetHour(hour01); }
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
            Nodes.Tick(dt);
        }
    }

    internal sealed class WorldTicker : MonoBehaviour
    {
        public ValleyWorld World;
        void Update() { World?.Tick(Time.deltaTime); }
    }
}
