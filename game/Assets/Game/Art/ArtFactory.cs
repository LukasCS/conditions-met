// All models of the game, made in code. How to use them: ArtGuide.cs.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Art
{
    public static class ArtFactory
    {
        public static IArt Create() => new ArtStore();
    }

    internal sealed class ArtStore : IArt
    {
        readonly Dictionary<string, Lazy<Model>> built = new Dictionary<string, Lazy<Model>>();
        readonly Dictionary<string, int> made = new Dictionary<string, int>();
        readonly List<string> ids = new List<string>();
        readonly Materials look = new Materials();
        public readonly Task Warm;                     // done when every model is built

        public ArtStore()
        {
            Recipes.AddAll(this);
            // The models are plain data, so worker threads build them while the game starts. Create waits only for a model that is not ready.
            var all = new List<Lazy<Model>>(built.Values);
            Warm = Task.Run(() => Parallel.ForEach(all, new ParallelOptions { MaxDegreeOfParallelism = Mathf.Clamp(Environment.ProcessorCount / 4, 1, 4) }, m => { try { _ = m.Value; } catch { /* reported by Create */ } }));
        }

        public void Add(string id, Func<Model> recipe)
        {
            Func<Model> make = () => Slim.Fit(recipe(), Recipes.Limit(id), Recipes.Care(id));
            ids.Add(id);
            built[id] = new Lazy<Model>(make, true);
        }

        public IReadOnlyList<string> AllIds => ids;

        /// Null for an unknown id.
        internal Model Find(string id) => id != null && built.TryGetValue(id, out var m) ? m.Value : null;

        public GameObject Create(string id, Transform parent)
        {
            made.TryGetValue(id ?? "", out int count); made[id ?? ""] = count + 1;
            string use = id;
            if (id == "shrine.banner") use = "shrine.banner." + (count % Recipes.Banners + 1);       // no two broken banners look the same
            Model model = null;
            try { model = Find(use); }
            catch (Exception e) { Debug.LogError("CM ART FAILED " + id + " " + e); }
            GameObject go = model == null ? Missing(id, parent) : model.Make(parent, look);
            go.name = id;
            if (model != null && model.Kit != null && model.Kit.Unit && go.TryGetComponent(out MeshRenderer r))
            {
                uint variant = (uint)(count * 37 + 11) & 63;      // walks through all 64 looks
                Team side = Recipes.IsEnemy(id) ? Team.Enemy : Team.Player;
                r.SetShaderUserValue(variant << 18 | (uint)side << 12);
            }
            return go;
        }

        public void SetUnitAnimation(GameObject unit, Activity activity, float phase01, Team team, float hitFlash01)
        {
            if (unit == null || !unit.TryGetComponent(out MeshRenderer r)) return;
            float round = activity == Activity.Dying ? Mathf.Clamp01(phase01) * 255 : Mathf.Repeat(phase01, 1) * 256;
            uint value = (uint)Mathf.Min(255, (int)round) | (uint)activity << 8 | (uint)team << 12 | (uint)(Mathf.Clamp01(hitFlash01) * 15 + 0.5f) << 14;
            r.SetShaderUserValue(r.GetShaderUserValue() & (63u << 18) | value);
        }

        Mesh cube; Material magenta;

        GameObject Missing(string id, Transform parent)
        {
            Debug.LogWarning("CM ART: no model with the id " + id);
            if (cube == null)
            {
                var k = new Kit(); k.Paint = Color.magenta; k.Box(Vector3.zero, Vector3.one, 0.05f);
                cube = new Mesh { name = "missing", hideFlags = HideFlags.DontSave };
                cube.SetVertices(k.Pos); cube.SetNormals(k.Nor); cube.SetTriangles(k.Tris[0], 0);
                magenta = new Material(Resources.Load<Shader>("CMFlat")) { hideFlags = HideFlags.DontSave };
                magenta.SetColor("_Color", Color.magenta);
            }
            var go = new GameObject(id ?? "null", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = cube; go.GetComponent<MeshRenderer>().sharedMaterial = magenta;
            return go;
        }
    }
}
