// Every building of the simulation as a model: it rises while it is built, smokes when it is hurt, falls to rubble.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class BuildingView
    {
        public int Id; public BuildingKind Kind; public Team Team; public V2 Pos; public int Turns;
        public GameObject Go, Site;
        public Vector3 At;
        public float Height = 5, Size, Hp, MaxHp, Progress, Flash, FallAge, Smoke, Pop = 1;
        public int Age, Queue; public UnitKind Training; public float TrainProgress; public V2 Rally;
        public bool Falling, Hovered, Dressed;
        public float Stamp;

        public Vector3 Top => At + Vector3.up * Height;
        public bool Finished => Progress >= 1;
    }

    internal sealed class BuildingViews
    {
        const float FallSeconds = 2.2f, RubbleSeconds = 25;
        readonly Field field;
        readonly List<BuildingView> all = new List<BuildingView>();
        readonly List<(GameObject go, float left)> rubble = new List<(GameObject, float)>();
        float stamp;

        public BuildingViews(Field field) { this.field = field; }

        public IReadOnlyList<BuildingView> All => all;

        public BuildingView Find(int id)
        {
            for (int i = 0; i < all.Count; i++) if (all[i].Id == id && !all[i].Falling) return all[i];
            return null;
        }

        public BuildingView FindKind(BuildingKind kind, Team team)
        {
            for (int i = 0; i < all.Count; i++) if (all[i].Kind == kind && all[i].Team == team && !all[i].Falling) return all[i];
            return null;
        }

        void Dress(BuildingView v, int age)
        {
            if (v.Go != null) Things.Remove(v.Go);
            v.Age = age;
            v.Go = field.S.Art.Create(ArtIds.Building(v.Kind, age), field.Root);
            v.Go.transform.SetPositionAndRotation(v.At, Quaternion.Euler(0, v.Turns * 90, 0));
            v.Height = Mathf.Max(2, HeightOf(v.Go));
            v.Dressed = true;
        }

        static float HeightOf(GameObject go)
        {
            float top = 0;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) top = Mathf.Max(top, r.bounds.max.y - go.transform.position.y);
            return top;
        }

        public void Capture(ISim sim, bool jump = false)
        {
            stamp++;
            IReadOnlyList<BuildingState> list = sim.Buildings;
            for (int i = 0; i < list.Count; i++)
            {
                BuildingState b = list[i];
                if (b.Hp <= 0) continue;
                BuildingView v = Find(b.Id);
                if (v != null && v.Kind != b.Kind) { v.Falling = true; v.FallAge = 99; v = null; }
                if (v == null)
                {
                    v = new BuildingView { Id = b.Id, Kind = b.Kind, Team = b.Team, Pos = b.Pos, Turns = b.QuarterTurns, Size = Facts.SizeOf(b.Kind), Progress = b.BuildProgress,
                        At = field.S.World.ToWorld(b.Pos) };
                    Dress(v, b.Team == Team.Player ? sim.Player.Age : 1);
                    all.Add(v);
                    if (b.BuildProgress < 1)
                    {
                        v.Site = field.S.Art.Create("building.site." + (int)v.Size, field.Root);
                        v.Site.transform.SetPositionAndRotation(v.At, v.Go.transform.rotation);
                        if (!jump) field.Effects.Dust(v.At, v.Size * 0.6f, 16, Paint.Dust);
                    }
                }
                v.Stamp = stamp;
                if (b.Hp < v.Hp - 0.01f) v.Flash = 1;
                v.Hp = b.Hp; v.MaxHp = b.MaxHp;
                v.Queue = b.QueueLength; v.Training = b.Training; v.TrainProgress = b.TrainProgress; v.Rally = b.Rally;
                if (v.Progress < 1 && b.BuildProgress >= 1)
                {
                    if (v.Site != null) { Things.Remove(v.Site); v.Site = null; }
                    if (!jump) { v.Pop = 0; field.Effects.Dust(v.At, v.Size * 0.7f, 26, Paint.Dust); field.Effects.Burst(v.Top, Paint.Warm, 14, 4, 0.18f, 1); }
                }
                v.Progress = b.BuildProgress;
                if (b.Team == Team.Player && v.Age != sim.Player.Age)
                {
                    bool hovered = v.Hovered; v.Hovered = false;
                    Dress(v, sim.Player.Age);
                    if (!jump) { v.Pop = 0; field.Effects.Dust(v.At, v.Size * 0.7f, 18, Paint.Dust); }
                    SetHover(v, hovered);
                }
            }
            for (int i = all.Count - 1; i >= 0; i--)
            {
                BuildingView v = all[i];
                if (v.Stamp == stamp || v.Falling) continue;
                if (jump) { Drop(v); all.RemoveAt(i); continue; }
                v.Falling = true; v.FallAge = 0;
                field.S.Audio.Play("building.fall", v.At);
                field.Effects.Dust(v.At, v.Size * 0.8f, 50, Paint.Dust);
                field.Effects.Burst(v.At + Vector3.up * v.Height * 0.5f, Paint.Wood, 30, 7, 0.28f, 1.4f, 9, 0, Mark.Solid);
            }
        }

        static void Drop(BuildingView v) { Things.Remove(v.Go); if (v.Site != null) Things.Remove(v.Site); v.Go = null; v.Site = null; }

        public void Clear()
        {
            foreach (BuildingView v in all) Drop(v);
            all.Clear();
            foreach (var r in rubble) Things.Remove(r.go);
            rubble.Clear();
        }

        public void SetHover(BuildingView v, bool on)
        {
            if (v == null || v.Hovered == on || v.Go == null) return;
            v.Hovered = on;
            if (on) ShaderNames.SetLook(v.Go, 0.35f, 0, Color.white);
            else foreach (Renderer r in v.Go.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null);
        }

        /// The building under this point of the ground, or null. grow = metres around it that count too.
        public BuildingView At(V2 p, float grow = 0)
        {
            for (int i = 0; i < all.Count; i++)
            {
                BuildingView v = all[i];
                float half = v.Size * 0.5f + grow;
                if (!v.Falling && Mathf.Abs(p.X - v.Pos.X) <= half && Mathf.Abs(p.Z - v.Pos.Z) <= half) return v;
            }
            return null;
        }

        /// The first building that the ray hits.
        public BuildingView Hit(Ray ray, float most, out float way)
        {
            BuildingView best = null; way = most;
            for (int i = 0; i < all.Count; i++)
            {
                BuildingView v = all[i];
                if (v.Falling) continue;
                float height = v.Kind == BuildingKind.Farm ? 1.2f : v.Height * 0.85f;
                var box = new Bounds(v.At + Vector3.up * height * 0.5f, new Vector3(v.Size, height, v.Size));
                if (box.IntersectRay(ray, out float d) && d < way) { way = d; best = v; }
            }
            return best;
        }

        public void Draw(float dt, float time)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                BuildingView v = all[i];
                Transform t = v.Go.transform;
                if (v.Falling)
                {
                    v.FallAge += dt;
                    float f = v.FallAge / FallSeconds;
                    if (f >= 1)
                    {
                        if (v.FallAge < 50)
                        {
                            GameObject r = field.S.Art.Create("building.rubble." + (int)v.Size, field.Root);
                            r.transform.SetPositionAndRotation(v.At, t.rotation);
                            rubble.Add((r, RubbleSeconds));
                        }
                        Drop(v); all.RemoveAt(i);
                        continue;
                    }
                    t.position = v.At - Vector3.up * (v.Height * f * f);
                    t.rotation = Quaternion.Euler(f * 9, v.Turns * 90, f * -6);
                    if (Mathf.Repeat(v.FallAge, 0.12f) < dt) field.Effects.Dust(v.At, v.Size * 0.6f, 5, Paint.Dust);
                    continue;
                }

                float rise = v.Finished ? 1 : 0.06f + 0.94f * v.Progress;
                if (v.Pop < 1) { v.Pop = Mathf.Min(1, v.Pop + dt * 2.5f); rise *= 1 + Mathf.Sin(v.Pop * Mathf.PI) * 0.12f; }
                float shake = v.Flash > 0 ? Mathf.Sin(field.Clock * 60) * v.Flash * 0.05f : 0;
                v.Flash = Mathf.Max(0, v.Flash - dt * 4);
                t.localScale = new Vector3(1, rise, 1);
                t.position = v.At + new Vector3(shake, 0, 0);

                float part = v.MaxHp > 0 ? v.Hp / v.MaxHp : 1;
                bool near = field.S.Rig.Level != ViewLevel.Sky;
                if (v.Finished && part < 0.98f && near)
                    field.Marks.OnGround(v.Pos, v.Size * 0.78f, (v.Team == Team.Enemy ? Paint.Enemy : Color32.Lerp(Paint.Red, Paint.Heal, part)).With(0.8f), Mark.Ring, part, 0.93f, 0.15f, 0.2f);
                if (v.Finished && part < 0.55f && time > 0)
                {
                    v.Smoke -= dt;
                    if (v.Smoke <= 0)
                    {
                        v.Smoke = 0.09f;
                        float a = field.Clock * 7 + v.Id;
                        Vector3 p = v.At + new Vector3(Mathf.Sin(a) * v.Size * 0.28f, v.Height * 0.62f, Mathf.Cos(a * 1.3f) * v.Size * 0.28f);
                        field.Effects.Smoke(p, 1.1f, Paint.Night, 0.45f);
                        if (part < 0.35f) { field.Effects.Flame(p, 0.9f); field.Effects.Flame(p, 0.7f); }
                    }
                }
                else if (v.Finished && time > 0 && near && (v.Kind == BuildingKind.House || v.Kind == BuildingKind.Hall))
                {
                    v.Smoke -= dt;                          // the hearth burns: people live here
                    if (v.Smoke <= 0) { v.Smoke = 0.45f; field.Effects.Smoke(v.Top - Vector3.up * 0.2f, 0.4f, Paint.White, 0.22f); }
                }
                if (!v.Finished && near)
                    field.Marks.OnGround(v.Pos, v.Size * 0.78f, Paint.Gold.With(0.85f), Mark.Ring, v.Progress, 0.93f, 0.2f, 0.2f);
            }
            for (int i = rubble.Count - 1; i >= 0; i--)
            {
                float left = rubble[i].left - dt;
                if (left < 3) rubble[i].go.transform.position -= Vector3.up * dt * 0.6f;
                if (left <= 0) { Things.Remove(rubble[i].go); rubble.RemoveAt(i); } else rubble[i] = (rubble[i].go, left);
            }
        }
    }
}
