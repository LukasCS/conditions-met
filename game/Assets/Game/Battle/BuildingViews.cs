// Every building of the simulation as a model: it rises while it is built, smokes when it is hurt, falls to rubble.
// Houses of the Liraen pull out their roots and walk on them. Houses of the Gorrak stand on the backs of great beasts, which lie down where the
// tribe rests and get up when it goes on.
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
        public BuildingMotion Motion; public V2 MoveGoal; public float MoveProgress, FacingDeg;
        public bool GateOpen; public float Open;
        public Vector3 Last, Now;                // two steps of the simulation, for buildings on their way
        public float Turn, Lift, Up, Step;       // drawn angle, metres over the ground, 0 = rests, 1 = stands on its feet; phase of the steps
        public bool WasMoving;
        public GameObject Feet; public float FeetHeight, FeetScale = 1; public bool Beast;
        public GameObject Hearth, Fire; public bool Lit;       // smoke of the chimney, smoke of a building that burns; Lit = its colours show a hit

        public bool Moves => Motion != BuildingMotion.Fixed;
        public BuildingRole Role => Facts.RoleOf(Kind);
        public Vector3 Top => At + Vector3.up * (Height + Lift);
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

        public BuildingView FindRole(BuildingRole role, Team team)
        {
            for (int i = 0; i < all.Count; i++) if (all[i].Role == role && all[i].Team == team && !all[i].Falling) return all[i];
            return null;
        }

        /// Three looks: Hearth Age, Banner Age, the later ages. A building of a later age never has the look of an earlier one.
        static int LookOf(BuildingKind kind, Team team, ISim sim) => Mathf.Clamp(Mathf.Max(team == Team.Player ? sim.Player.Age : 1, Facts.AgeOf(kind)), 1, 3);

        const float OnBeast = 0.72f;             // a house on a back is smaller than one on the ground
        void Dress(BuildingView v, int age)
        {
            if (v.Go != null) Things.Remove(v.Go);
            v.Age = age;
            v.Go = field.S.Art.Create(ArtIds.Building(v.Kind, age), field.Root);
            field.S.Art.SetUnitAnimation(v.Go, Activity.Idle, 0, v.Team, 0);      // banners and awnings in the colour of the side
            v.Go.transform.SetPositionAndRotation(v.At, Quaternion.Euler(0, v.Turns * 90, 0));
            v.Height = Mathf.Max(2, HeightOf(v.Go));
            v.Beast = Rules.Of(v.Kind).Walk == BuildingWalk.Always;
            if (v.Beast) { v.Height *= OnBeast; if (v.Feet == null) MakeFeet(v, "beast.giant"); }
            v.Dressed = true;
        }

        /// The beast under a house of the Gorrak, or the roots under a house of the Liraen, as big as the house needs them.
        void MakeFeet(BuildingView v, string id)
        {
            v.Feet = field.S.Art.Create(id, field.Root);
            Transform t = v.Feet.transform;
            t.SetPositionAndRotation(Vector3.zero, Quaternion.identity); t.localScale = Vector3.one;
            var box = new Bounds(); bool any = false;
            foreach (Renderer r in v.Feet.GetComponentsInChildren<Renderer>()) { if (any) box.Encapsulate(r.bounds); else { box = r.bounds; any = true; } }
            float wide = Mathf.Max(0.1f, v.Beast ? box.size.z : Mathf.Max(box.size.x, box.size.z));
            v.FeetScale = v.Size * (v.Beast ? 1.45f : 0.95f) / wide;
            Transform back = null;
            foreach (Transform c in v.Feet.GetComponentsInChildren<Transform>()) if (c.name == "back") back = c;
            v.FeetHeight = (back != null ? back.position.y : box.max.y * 0.9f) * v.FeetScale;
            t.localScale = Vector3.one * v.FeetScale;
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
                        At = field.S.World.ToWorld(b.Pos), GateOpen = b.GateOpen, Open = b.GateOpen ? 1 : 0, Motion = b.Motion };
                    v.Last = v.Now = v.At;
                    v.Turn = b.Motion == BuildingMotion.Walking ? b.FacingDeg : v.Turns * 90;
                    Dress(v, LookOf(b.Kind, b.Team, sim));
                    all.Add(v);
                    if (b.BuildProgress < 1)
                    {
                        v.Site = field.S.Art.Create("building.site." + (int)v.Size, field.Root);
                        v.Site.transform.SetPositionAndRotation(v.At, v.Go.transform.rotation);
                        if (!jump) field.Effects.Dust(v.At, v.Size * 0.6f, 16, Paint.Dust);
                    }
                }
                v.Stamp = stamp;
                if (v.Motion != BuildingMotion.Fixed || b.Motion != BuildingMotion.Fixed || b.Pos.X != v.Pos.X || b.Pos.Z != v.Pos.Z)
                {
                    v.Pos = b.Pos;
                    Vector3 now = field.S.World.ToWorld(b.Pos);
                    v.Last = jump ? now : v.Now; v.Now = now;
                    v.MoveGoal = b.MoveGoal; v.MoveProgress = b.MoveProgress; v.FacingDeg = b.FacingDeg;
                }
                else v.Last = v.Now;
                v.Motion = b.Motion; v.Turns = b.QuarterTurns; v.GateOpen = b.GateOpen; v.Team = b.Team;
                if (b.Hp < v.Hp - 0.01f) v.Flash = 1;
                v.Hp = b.Hp; v.MaxHp = b.MaxHp;
                v.Queue = b.QueueLength; v.Training = b.Training; v.TrainProgress = b.TrainProgress; v.Rally = b.Rally;
                if (v.Progress < 1 && b.BuildProgress >= 1)
                {
                    if (v.Site != null) { Things.Remove(v.Site); v.Site = null; }
                    if (!jump) { v.Pop = 0; field.Effects.Dust(v.At, v.Size * 0.7f, 26, Paint.Dust); field.Effects.Burst(v.Top, Paint.Warm, 14, 4, 0.18f, 1); }
                }
                v.Progress = b.BuildProgress;
                int look = LookOf(b.Kind, b.Team, sim);
                if (b.Team == Team.Player && v.Age != look)
                {
                    bool hovered = v.Hovered; v.Hovered = false;
                    Dress(v, look);
                    if (!jump) { v.Pop = 0; field.Effects.Dust(v.At, v.Size * 0.7f, 18, Paint.Dust); }
                    SetHover(v, hovered);
                }
            }
            for (int i = all.Count - 1; i >= 0; i--)
            {
                BuildingView v = all[i];
                if (v.Stamp == stamp || v.Falling) continue;
                if (jump) { Drop(v); all.RemoveAt(i); continue; }
                v.Falling = true; v.FallAge = 0; Smokeless(v);
                field.S.Audio.Play("building.fall", v.At);
                field.Effects.Dust(v.At, v.Size * 0.8f, 50, Paint.Dust);
                field.Effects.Burst(v.At + Vector3.up * v.Height * 0.5f, Paint.Wood, 30, 7, 0.28f, 1.4f, 9, 0, Mark.Solid);
            }
        }

        static void Drop(BuildingView v) { Things.Remove(v.Go); if (v.Site != null) Things.Remove(v.Site); if (v.Feet != null) Things.Remove(v.Feet); Smokeless(v); v.Go = null; v.Site = null; v.Feet = null; }
        static void Smokeless(BuildingView v) { if (v.Hearth != null) Things.Remove(v.Hearth); if (v.Fire != null) Things.Remove(v.Fire); v.Hearth = v.Fire = null; }

        /// Veils of smoke at this place, as long as somebody asks for them.
        void Veil(ref GameObject smoke, string id, bool on, Vector3 at, float size)
        {
            if (!on) { if (smoke != null && smoke.activeSelf) smoke.SetActive(false); return; }
            if (smoke == null) smoke = field.S.Art.Create(id, field.Root);
            if (!smoke.activeSelf) smoke.SetActive(true);
            smoke.transform.position = at; smoke.transform.localScale = Vector3.one * size;
        }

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

        /// A building of this size would stand in another one here.
        public bool Overlaps(V2 p, float size)
        {
            for (int i = 0; i < all.Count; i++)
            {
                BuildingView v = all[i];
                float room = (v.Size + size) * 0.5f - 0.05f;
                if (!v.Falling && v.Motion != BuildingMotion.Walking && Mathf.Abs(p.X - v.Pos.X) < room && Mathf.Abs(p.Z - v.Pos.Z) < room) return true;
            }
            return false;
        }

        /// The first building that the ray hits.
        public BuildingView Hit(Ray ray, float most, out float way)
        {
            BuildingView best = null; way = most;
            for (int i = 0; i < all.Count; i++)
            {
                BuildingView v = all[i];
                if (v.Falling) continue;
                float height = v.Role == BuildingRole.Farm && !v.Beast ? 1.2f : v.Height * 0.85f + v.Lift;
                var box = new Bounds(v.At + Vector3.up * height * 0.5f, new Vector3(v.Size, height, v.Size));
                if (box.IntersectRay(ray, out float d) && d < way) { way = d; best = v; }
            }
            return best;
        }

        /// Where the building and its feet are in this frame.
        void Move(BuildingView v, float blend, float dt, float time)
        {
            v.At = Vector3.Lerp(v.Last, v.Now, blend);
            bool walks = v.Motion == BuildingMotion.Walking;
            v.Turn = Mathf.MoveTowardsAngle(v.Turn, walks ? v.FacingDeg : v.Turns * 90, time * 50);
            float up = v.Motion == BuildingMotion.Rising ? v.MoveProgress : walks ? 1 : v.Motion == BuildingMotion.Settling ? 1 - v.MoveProgress : 0;
            v.Up = Mathf.MoveTowards(v.Up, up, (v.Beast ? 0.7f : 1.5f) * time);
            float before = v.Step;
            if (walks && time > 0)
            {
                v.Step = Mathf.Repeat(v.Step + time * 0.42f, 1);
                bool down = before < 0.5f && v.Step >= 0.5f || v.Step < before;
                if (down && field.S.Rig.Level != ViewLevel.Sky)
                {
                    field.Effects.Dust(v.At, v.Size * 0.5f, 7, Paint.Dust);
                    field.S.Audio.Play("building.walk", v.At, v.Role == BuildingRole.Hall ? 0.8f : 0.45f);
                }
            }
            if (!v.Beast && v.Up > 0 && v.Feet == null) MakeFeet(v, "root.feet");
            if (!v.Beast && v.Up <= 0 && v.Feet != null) { Things.Remove(v.Feet); v.Feet = null; }
            if (v.Feet == null) { v.Lift = 0; return; }
            float ease = Mathf.SmoothStep(0, 1, v.Up), bob = walks ? Mathf.Abs(Mathf.Sin(v.Step * Mathf.PI * 2)) * v.Size * 0.02f : 0;
            // A beast that rests lies on its belly: more than half of it is under the ground line.
            float sunk = v.FeetHeight * (v.Beast ? 0.52f : 0.94f) * (1 - ease);
            float grown = v.Finished ? 1 : 0.06f + 0.94f * v.Progress;
            v.Lift = v.FeetHeight - sunk + bob;
            v.Feet.transform.SetPositionAndRotation(v.At + Vector3.up * (bob - sunk), Quaternion.Euler(0, v.Turn, walks ? Mathf.Sin(v.Step * Mathf.PI * 2) * 1.5f : 0));
            v.Feet.transform.localScale = Vector3.one * (v.FeetScale * (v.Beast ? Mathf.Lerp(0.4f, 1, grown) : 1));
            if (v.Beast) field.S.Art.SetUnitAnimation(v.Feet, walks ? Activity.Walk : Activity.Idle, walks ? v.Step : Mathf.Repeat(field.Clock * 0.25f + v.Id * 0.3f, 1), v.Team, v.Flash);
        }

        /// A gate opens and closes in half a second. Models that can not do it sink into the ground.
        void Leaves(BuildingView v, Transform t, float time)
        {
            v.Open = Mathf.MoveTowards(v.Open, v.GateOpen ? 1 : 0, Mathf.Max(time, 0) * 2);
            if (field.Motion != null) field.Motion.SetGate(v.Go, v.Open);
            else t.position -= Vector3.up * (v.Open * v.Height * 0.6f);
        }

        /// The flash of a hit. Weak, because a building under attack is hit all the time and must keep its colours.
        void Glow(BuildingView v)
        {
            field.S.Art.SetUnitAnimation(v.Go, Activity.Idle, 0, v.Team, v.Flash * 0.35f);
            if (v.Falling && v.Beast && v.Feet != null) field.S.Art.SetUnitAnimation(v.Feet, Activity.Idle, 0, v.Team, v.Flash * 0.35f);
        }

        public void Draw(float blend, float dt, float time)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                BuildingView v = all[i];
                Transform t = v.Go.transform;
                if (v.Falling)
                {
                    v.FallAge += dt;
                    if (v.Flash > 0 || v.Lit) { v.Flash = Mathf.Max(0, v.Flash - dt * 4); v.Lit = v.Flash > 0; Glow(v); }      // the flash of the last hit goes out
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
                    t.position = v.At + Vector3.up * (v.Lift * (1 - f) - v.Height * f * f);
                    t.rotation = Quaternion.Euler(f * 9, v.Turn, f * -6);
                    if (v.Feet != null) v.Feet.transform.position = v.At - Vector3.up * (v.FeetHeight * f * 1.3f);
                    if (Mathf.Repeat(v.FallAge, 0.12f) < dt) field.Effects.Dust(v.At, v.Size * 0.6f, 5, Paint.Dust);
                    continue;
                }

                bool still = !v.Moves && v.Up <= 0 && !v.Beast && v.Feet == null;
                if (!still || v.Turn != v.Turns * 90) Move(v, blend, dt, time);
                float rise = v.Finished ? 1 : 0.06f + 0.94f * v.Progress;
                if (v.Pop < 1) { v.Pop = Mathf.Min(1, v.Pop + dt * 2.5f); rise *= 1 + Mathf.Sin(v.Pop * Mathf.PI) * 0.12f; }
                float shake = v.Flash > 0 ? Mathf.Sin(field.Clock * 60) * v.Flash * 0.05f : 0;
                v.Flash = Mathf.Max(0, v.Flash - dt * 4);
                float small = v.Beast ? OnBeast : 1;
                t.localScale = new Vector3(small, rise * small, small);
                float lean = v.Motion == BuildingMotion.Walking ? Mathf.Sin(v.Step * Mathf.PI * 2) * 2.2f : v.Moves ? Mathf.Sin(field.Clock * 9) * 0.8f : 0;
                t.SetPositionAndRotation(v.At + new Vector3(shake, v.Lift, 0), Quaternion.Euler(0, v.Turn, lean));
                if (v.Moves) field.Motion?.SetBuildingMotion(v.Go, v.Motion, v.Motion == BuildingMotion.Walking ? v.Step : v.MoveProgress);
                else if (v.WasMoving) field.Motion?.SetBuildingMotion(v.Go, BuildingMotion.Fixed, 0);
                v.WasMoving = v.Moves;
                if (v.Role == BuildingRole.Gate) Leaves(v, t, time);
                if (v.Moves && v.Team == Team.Player && v.Motion != BuildingMotion.Settling && field.S.Rig.Level != ViewLevel.Sky)
                {
                    field.Marks.OnGround(v.MoveGoal, v.Size * 0.6f, Paint.Leaf.With(0.55f + 0.2f * Mathf.Sin(field.Clock * 4)), Mark.Ring, 1, 0.9f, 0.5f);
                    field.Marks.LineOnGround(v.Pos, v.MoveGoal, 0.35f, -field.Clock * 2, Paint.Leaf.With(0.45f), 0.3f);
                }

                float part = v.MaxHp > 0 ? v.Hp / v.MaxHp : 1;
                bool near = field.S.Rig.Level != ViewLevel.Sky;
                if (v.Finished && part < 0.98f && near)
                    field.Marks.OnGround(v.Pos, v.Size * 0.78f, (v.Team == Team.Enemy ? Paint.Enemy : Color32.Lerp(Paint.Red, Paint.Heal, part)).With(0.8f), Mark.Ring, part, 0.93f, 0.15f, 0.2f);
                bool burns = v.Finished && part < 0.55f;
                bool hearth = v.Finished && !burns && near && (v.Role == BuildingRole.House || v.Role == BuildingRole.Hall) && Facts.RaceOf(v.Kind) != Race.Liraen;       // people live here
                Veil(ref v.Hearth, "prop.smoke", hearth, v.Top - Vector3.up * 0.35f, v.Role == BuildingRole.Hall ? 1.25f : 0.85f);
                Veil(ref v.Fire, "prop.smoke.dark", burns, v.At + Vector3.up * (v.Lift + v.Height * 0.5f), v.Size * (part < 0.35f ? 0.34f : 0.24f));
                bool lit = v.Flash > 0;
                if (lit || v.Lit) { v.Lit = lit; if (!v.Moves) Glow(v); }
                if (burns && time > 0)
                {
                    v.Smoke -= dt;
                    if (v.Smoke <= 0)
                    {
                        v.Smoke = 0.09f;
                        float a = field.Clock * 7 + v.Id;
                        Vector3 p = v.At + new Vector3(Mathf.Sin(a) * v.Size * 0.28f, v.Height * 0.62f, Mathf.Cos(a * 1.3f) * v.Size * 0.28f);
                        if (part < 0.35f) { field.Effects.Flame(p, 0.9f); field.Effects.Flame(p, 0.7f); }
                    }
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
