// Every unit of the simulation as a model. The simulation steps 20 times per second; the picture blends between the last two steps.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class UnitView
    {
        public int Id; public UnitKind Kind; public Team Team;
        public GameObject Go; public Transform T;
        public Vector3 Last, Now, Shown;         // two steps of the simulation, and what is drawn
        public float Facing, Phase, Flash, Hp, MaxHp, LeftFor, DieAge, FlyAge = 1, FlyFor = FlyNormal, HoldAge, Born, Stamp;
        public const float FlyNormal = 0.3f;
        public Vector3 FlyFrom;
        public Activity Activity; public int Target;
        public bool Selected, Hovered, Alive, Held, Reborn;
        public bool Off;                         // the model is switched off: sky level, under the ground, or an enemy nobody sees
        public bool Below, Unseen;               // in a tunnel; hidden under trees (UnitState.Hidden)
        public float LastHigh, High;             // metres above the ground while it is thrown
        public Side HeldBy; public Vector3 HoldPoint;
        public ResourceKind Carry; public int CarryAmount;

        /// Can be pointed at, taken or hit now.
        public bool There => Alive && !Held && !Below && High <= 0 && (Team == Team.Player || !Unseen);
        public Vector3 Centre => Shown + Vector3.up * (Facts.HeightOf(Kind) * 0.5f);
        public Vector3 Top => Shown + Vector3.up * Facts.HeightOf(Kind);
    }

    internal sealed class UnitViews
    {
        const float FlySeconds = 0.2f, LieSeconds = 5f;

        readonly Field field;
        readonly Dictionary<int, UnitView> byId = new Dictionary<int, UnitView>();
        readonly List<UnitView> all = new List<UnitView>();
        readonly Dictionary<UnitKind, Stack<GameObject>> pool = new Dictionary<UnitKind, Stack<GameObject>>();
        float stamp;
        int workSounds, stepSounds;
        /// No sounds of work and steps: the last scene has its own.
        public bool Quiet;
        float workSoundTime;

        public UnitViews(Field field) { this.field = field; }

        public List<UnitView> All => all;           // only to read; as a List, foreach makes no garbage
        public UnitView Find(int id) => byId.TryGetValue(id, out UnitView v) ? v : null;
        public bool Centre(int id, out Vector3 at)
        {
            bool has = byId.TryGetValue(id, out UnitView v);
            at = has ? v.Centre : default;
            return has;
        }

        GameObject Take(UnitKind kind)
        {
            if (pool.TryGetValue(kind, out var stack) && stack.Count > 0) { GameObject old = stack.Pop(); old.SetActive(true); return old; }
            return field.S.Art.Create(ArtIds.Unit(kind), field.Root);
        }

        void Give(UnitView v)
        {
            if (!pool.TryGetValue(v.Kind, out var stack)) pool[v.Kind] = stack = new Stack<GameObject>();
            if (v.Hovered || v.Unseen) ClearLook(v.Go);
            v.Go.SetActive(false);
            stack.Push(v.Go);
        }

        /// Call it after every step of the simulation.
        public void Capture(ISim sim, bool jump = false)
        {
            stamp++;
            IReadOnlyList<UnitState> units = sim.Units;
            for (int i = 0; i < units.Count; i++)
            {
                UnitState u = units[i];
                Vector3 at = field.S.World.ToWorld(u.Pos);
                if (!byId.TryGetValue(u.Id, out UnitView v) || v.Kind != u.Kind)
                {
                    if (v != null) Remove(v);
                    v = new UnitView { Id = u.Id, Kind = u.Kind, Team = u.Team, Last = at, Now = at, Shown = at, Facing = u.FacingDeg, Phase = (u.Id * 0.37f) % 1f, Alive = true };
                    v.Go = Take(u.Kind); v.T = v.Go.transform;
                    byId[u.Id] = v; all.Add(v);
                }
                // Risen by the Oath: he stands at the Hall at once and does not slide there over the valley.
                v.Last = jump || u.Reborn && !v.Reborn ? at : v.Now; v.Now = at;
                v.LastHigh = jump ? u.Height : v.High; v.High = u.Height; v.Below = u.Below;
                if (v.Unseen != u.Hidden) { v.Unseen = u.Hidden; Look(v); if (v.Unseen && v.Team == Team.Player && !jump) field.Effects.Burst(at + Vector3.up * 1.5f, Paint.Leaf, 5, 1.2f, 0.12f, 0.9f, 2, 0, Mark.Solid); }
                v.Stamp = stamp;
                v.Hp = u.Hp; v.MaxHp = u.MaxHp; v.Target = u.TargetId;
                v.Carry = u.CarryKind; v.CarryAmount = u.CarryAmount; v.Reborn = u.Reborn;
                if (u.Activity != v.Activity)
                {
                    if (u.Activity == Activity.Attack) v.Phase = 0;
                    if (v.Activity == Activity.Dying) v.DieAge = 0;
                    v.Activity = u.Activity;
                }
                v.Alive = u.Activity != Activity.Dying && u.Hp > 0;
                if (u.Activity != Activity.Held) v.Facing = Mathf.MoveTowardsAngle(v.Facing, u.FacingDeg, Facts.Big(v.Kind) ? 9 : 30);
            }
            for (int i = all.Count - 1; i >= 0; i--)
            {
                UnitView v = all[i];
                if (v.Stamp == stamp) continue;
                // Gone from the simulation: it falls, lies there for a moment and sinks into the ground.
                v.Alive = false; v.Held = false; v.Selected = false; v.Activity = Activity.Dying; v.Last = v.Now;
                v.LeftFor += 0.05f;
                if (v.LeftFor > LieSeconds || jump) Remove(v);
            }
        }

        /// The selected workers. Without them the two nearest, those without work first.
        public int[] BuildersFor(V2 place)
        {
            var ids = new List<int>();
            foreach (int id in field.Selected) { UnitView v = Find(id); if (v != null && v.Alive && Facts.Worker(v.Kind)) ids.Add(id); }
            for (int n = 0; n < 2 && ids.Count == n; n++)
            {
                UnitView best = null; float most = float.MaxValue;
                foreach (UnitView v in all)
                {
                    if (!v.There || v.Team != Team.Player || !Facts.Worker(v.Kind) || ids.Contains(v.Id)) continue;
                    float d = (field.S.World.ToSim(v.Now) - place).Length + (v.Activity == Activity.Idle ? 0 : v.Activity == Activity.Build ? 200 : 60);
                    if (d < most) { most = d; best = v; }
                }
                if (best != null) ids.Add(best.Id);
            }
            return ids.ToArray();
        }

        void Remove(UnitView v) { byId.Remove(v.Id); all.Remove(v); Give(v); }

        public void Clear() { while (all.Count > 0) Remove(all[all.Count - 1]); }

        // ---- the hand ----

        public void Hold(UnitView v, Side by, Vector3 point)
        {
            if (!v.Held) { v.Held = true; v.HoldAge = 0; v.FlyFrom = v.Shown; }
            v.HeldBy = by; v.HoldPoint = point;
        }

        /// The unit leaves the hand and lands where the simulation says. to = where that will be, known one step earlier.
        public void LetGo(UnitView v, Vector3? to = null, float seconds = UnitView.FlyNormal)
        {
            if (!v.Held) return;
            if (to != null) v.Last = v.Now = to.Value;
            v.Held = false; v.FlyAge = 0; v.FlyFor = seconds; v.FlyFrom = v.Shown;
        }

        public void Flash(int id) { if (byId.TryGetValue(id, out UnitView v)) v.Flash = 1; }

        void ClearLook(GameObject go) { foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(null); }

        public void SetHover(UnitView v, bool on)
        {
            if (v == null || v.Hovered == on) return;
            v.Hovered = on;
            Look(v);
        }

        static readonly Color Shade = new Color(0.55f, 0.8f, 0.6f);
        void Look(UnitView v)
        {
            if (v.Hovered) ShaderNames.SetLook(v.Go, 0.7f, 0, Color.white);
            else if (v.Unseen && v.Team == Team.Player) ShaderNames.SetLook(v.Go, 0, 0.45f, Shade);      // the shade of the trees lies on it
            else ClearLook(v.Go);
        }

        // ---- every frame ----

        /// blend = 0 the last step, 1 the newest. time = seconds of the war in this frame (0 while it stands still).
        public void Draw(float blend, float dt, float time)
        {
            QuadBatch marks = field.Marks;
            bool sky = field.S.Rig.Level == ViewLevel.Sky;
            workSoundTime -= dt;
            if (workSoundTime <= 0) { workSoundTime = 0.25f; workSounds = stepSounds = 0; }
            float realPulse = 0.75f + 0.25f * Mathf.Sin(field.Clock * 5);

            for (int i = 0; i < all.Count; i++)
            {
                UnitView v = all[i];
                Vector3 at = Vector3.Lerp(v.Last, v.Now, blend);
                Quaternion turn = Quaternion.Euler(0, v.Facing, 0);
                Activity activity = v.Activity;
                float before = v.Phase;

                if (v.Held)
                {
                    v.HoldAge += dt;
                    float t = Mathf.SmoothStep(0, 1, v.HoldAge / FlySeconds);
                    Vector3 hang = v.HoldPoint - Vector3.up * (Facts.HeightOf(v.Kind) * 0.92f);
                    at = Vector3.Lerp(v.FlyFrom, hang, t);
                    Vector3 look = field.Eyes - at; look.y = 0;
                    float sway = Mathf.Sin(v.HoldAge * 9) * 9, swing = Mathf.Sin(v.HoldAge * 5.3f) * 7;
                    turn = (look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : turn) * Quaternion.Euler(swing, sway * 0.6f, sway);
                    activity = Activity.Held;
                    v.Phase = Mathf.Repeat(v.Phase + dt * 1.0f, 1);
                }
                else
                {
                    if (v.FlyAge < v.FlyFor)      // out of the hand, down to the ground
                    {
                        v.FlyAge += dt;
                        float t = Mathf.Clamp01(v.FlyAge / v.FlyFor);
                        float high = Mathf.Lerp(v.FlyFrom.y, at.y, t * t);
                        at = Vector3.Lerp(v.FlyFrom, at, Mathf.SmoothStep(0, 1, t)); at.y = high;
                        activity = Activity.Held;
                        if (t >= 1 && v.High <= 0) field.Effects.Dust(at, 0.5f, 5, Paint.Dust);
                    }
                    float lift = Mathf.Lerp(v.LastHigh, v.High, blend);
                    if (lift > 0)                          // thrown by the hero: head first up, feet first down, arms wide
                    {
                        at.y += lift;
                        turn *= Quaternion.Euler(Mathf.Clamp((v.High - v.LastHigh) * -90, -55, 70), 0, Mathf.Sin(field.Clock * 7 + v.Id) * 16);
                        activity = Activity.Thrown;
                        if (Mathf.Repeat(field.Clock + v.Id * 0.013f, 0.05f) < dt) field.Effects.Mote(at + Vector3.up * 0.8f, Paint.White.With(0.5f), 0.16f, 0, 0.45f);
                    }
                    float speed = Vector3.Distance(v.Last, v.Now) / 0.05f;
                    v.Phase = NextPhase(v, activity, speed, dt, time);
                }

                if (activity == Activity.Dying)
                {
                    v.DieAge += dt;
                    v.Phase = Mathf.Clamp01(v.DieAge / 0.8f);
                    if (v.LeftFor > LieSeconds - 1.5f) at.y -= (v.LeftFor - LieSeconds + 1.5f) * 0.8f;
                }

                v.Shown = at;
                v.T.SetPositionAndRotation(at, turn);
                v.Flash = Mathf.Max(0, v.Flash - dt * 5);
                bool hide = sky && !v.Held || v.Below || v.Unseen && v.Team != Team.Player;
                if (hide != v.Off) { v.Off = hide; v.Go.SetActive(!hide); }
                if (!hide) field.S.Art.SetUnitAnimation(v.Go, activity, v.Phase, v.Team, v.Flash);

                if (!v.Alive || v.Held || hide && !sky) continue;
                if (time > 0 && before < 0.5f && v.Phase >= 0.5f) Stroke(v, activity);

                var spot = new V2(at.x, at.z);
                float ring = Facts.FootRing(v.Kind);
                if (!sky)
                {
                    if (v.Unseen)                         // own people under the trees: a leaf over the head says that nobody sees them
                    {
                        float leaf = Mathf.Clamp(0.0045f * field.Scale, 0.1f, 0.3f), swing = Mathf.Sin(field.Clock * 2 + v.Id) * 0.4f;
                        Transform head = field.S.Rig.Head;
                        Vector3 p = v.Top + Vector3.up * (leaf * 3), x = head.right * Mathf.Cos(swing) + head.up * Mathf.Sin(swing), y = head.up * Mathf.Cos(swing) - head.right * Mathf.Sin(swing);
                        field.Air.Plane(p, x * leaf * 0.6f, y * leaf * 1.5f, Paint.Leaf.With(0.95f), Mark.Spot, 0, 0, 0.7f);
                    }
                    if (v.Selected) marks.OnGround(spot, ring * 1.12f, Paint.Gold.With(0.95f), Mark.Ring, 1, 0.84f, 0.35f);
                    else if (v.Hovered) marks.OnGround(spot, ring * 1.2f, Paint.White.With(realPulse), Mark.Ring, 1, 0.86f, 0.5f);
                    if (v.Hp < v.MaxHp - 0.5f)
                    {
                        float part = Mathf.Clamp01(v.Hp / v.MaxHp);
                        Color32 c = v.Team == Team.Enemy ? Paint.Enemy : Color32.Lerp(Paint.Red, Paint.Heal, part * 1.2f - 0.1f);
                        marks.OnGround(spot, ring * 0.86f, c.With(0.9f), Mark.Ring, part, 0.72f, 0.2f);
                    }
                }
                if (v.Activity == Activity.Stunned && !hide)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float a = field.Clock * 5 + k * 2.094f;
                        Vector3 p = v.Top + new Vector3(Mathf.Sin(a) * 0.45f, 0.2f, Mathf.Cos(a) * 0.45f);
                        field.Air.Plane(p, field.S.Rig.Head.right * 0.13f, field.S.Rig.Head.up * 0.13f, Paint.Warm.With(0.9f), Mark.Spot, 0, 0, 0.8f);
                    }
                }
            }
        }

        static float NextPhase(UnitView v, Activity activity, float speed, float dt, float time)
        {
            switch (activity)
            {
                case Activity.Walk:
                case Activity.Carry:
                    float step = Facts.Big(v.Kind) ? 4 : Facts.Mounted(v.Kind) ? 3 : 1.5f;
                    return Mathf.Repeat(v.Phase + speed * time / step, 1);
                case Activity.Gather: case Activity.Build: return Mathf.Repeat(v.Phase + time / 1.2f, 1);
                case Activity.Attack: return Mathf.Repeat(v.Phase + time / Facts.HitEvery(v.Kind), 1);
                case Activity.Stunned: return Mathf.Repeat(v.Phase + time / 1.5f, 1);
                case Activity.Dying: return v.Phase;
                case Activity.Thrown: case Activity.Cheer: return Mathf.Repeat(v.Phase + dt / 0.8f, 1);
                default: return Mathf.Repeat(v.Phase + dt / 2f, 1);
            }
        }

        /// The tool hits: sound and small pieces. At most 3 working sounds in a quarter of a second.
        void Stroke(UnitView v, Activity activity)
        {
            if (Quiet) return;
            if (activity == Activity.Walk && Facts.Big(v.Kind) && field.S.Rig.Level != ViewLevel.Sky)
            {
                field.Effects.Dust(v.Shown, 0.8f, 3, Paint.Dust);
                if (stepSounds++ < 1) field.S.Audio.Play("unit.step.big", v.Shown, 0.4f);
                return;
            }
            if (activity != Activity.Gather && activity != Activity.Build) return;
            Vector3 at = v.Shown + v.T.forward * 0.8f + Vector3.up * 0.7f;
            string sound = "work.build";
            Color32 bits = Paint.Dust;
            if (activity == Activity.Gather)
            {
                ResourceKind kind = v.Carry != ResourceKind.None ? v.Carry : field.KindOfNode(v.Target);
                Race race = Facts.RaceOf(v.Kind);
                sound = kind == ResourceKind.Gold ? "work.gold" : kind == ResourceKind.Stone ? "work.stone" : kind == ResourceKind.Wood ? race == Race.Liraen ? "work.grow" : "work.wood" : race == Race.Gorrak ? "work.herd" : "work.food";
                bits = kind == ResourceKind.Wood && race == Race.Liraen ? Paint.Leaf : Paint.Of(kind);
            }
            if (field.S.Rig.Level != ViewLevel.Sky) field.Effects.Burst(at, bits, 3, 2.2f, 0.08f, 0.6f, 7, 0, Mark.Solid);
            if (workSounds++ < 3) field.S.Audio.Play(sound, at, 0.6f);
        }
    }
}
