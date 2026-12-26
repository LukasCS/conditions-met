// The people and animals that live here whether or not the hero looks: hamlet, mill, sheep, children, birds.
// All of it is outside the play area, so it never stands in the way of the rules. Only birds fly over the valley.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace CM.World
{
    internal sealed class Life
    {
        readonly LandShape land; readonly Store store; readonly IArt art;
        Transform sails; float sailSpeed = 28;

        sealed class Walker { public Transform Shape; public Spot Home; public Vector3 Pos, Goal; public float Wait, Phase, Yaw; public bool Child; public int Seed, Walks; }
        readonly List<Walker> walkers = new List<Walker>();

        sealed class Flock { public Vector3 Nest; public float Radius, Height, Speed, Up; public bool Rests; public Bird[] Birds; }
        sealed class Bird { public Transform Shape; public float Angle, Out, Lift, Beat, Size; }
        readonly List<Flock> flocks = new List<Flock>();

        public Life(LandShape land, Store store, IArt art)
        {
            this.land = land; this.store = store; this.art = art;
            Things(); Walkers(); Birds();
        }

        void Things()
        {
            var parent = store.Group("Hamlet");
            foreach (var t in land.Look.Things)
            {
                var go = art.Create(t.Id, parent);
                go.transform.SetPositionAndRotation(new Vector3(t.X, land.Height(t.X, t.Z) - 0.05f, t.Z), Quaternion.Euler(0, t.Yaw, 0));
                go.transform.localScale = Vector3.one * t.Scale;
                if (t.Id == "prop.mill") sails = go.transform.Find("sails");
            }
        }

        void Walkers()
        {
            var parent = store.Group("Walkers");
            int seed = 0;
            void Add(string id, Spot home, int count, bool child)
            {
                for (int i = 0; i < count; i++)
                {
                    seed++;
                    var w = new Walker { Shape = art.Create(id, parent).transform, Home = home, Child = child, Seed = seed, Wait = Noise.Pick(seed, 1) * 5, Phase = Noise.Pick(seed, 2) };
                    w.Pos = w.Goal = Place(w);
                    w.Yaw = Noise.Pick(seed, 4) * 360;
                    if (!child) w.Shape.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.1f, Noise.Pick(seed, 5));
                    walkers.Add(w);
                    Put(w);
                }
            }
            foreach (var s in land.Look.Sheep) Add("nature.sheep", s, 5, false);
            foreach (var s in land.Look.Children) Add("unit.child", s, 3, true);
        }

        Vector3 Place(Walker w)
        {
            w.Walks++;
            float a = Noise.Pick(w.Seed, w.Walks + 60) * Mathf.PI * 2, r = Mathf.Sqrt(Noise.Pick(w.Seed, w.Walks + 160)) * w.Home.Radius;
            float x = w.Home.Pos.X + Mathf.Cos(a) * r, z = w.Home.Pos.Z + Mathf.Sin(a) * r;
            return new Vector3(x, land.Height(x, z), z);
        }

        static void Put(Walker w) => w.Shape.SetPositionAndRotation(w.Pos, Quaternion.Euler(0, w.Yaw, 0));

        void Walk(Walker w, float dt, IPlayerRig rig)
        {
            Vector3 to = w.Goal - w.Pos; to.y = 0;
            float speed = w.Child ? 2.6f : 0.55f;
            bool walks = to.sqrMagnitude > 0.04f && w.Wait <= 0;
            float yaw = w.Yaw;
            if (walks)
            {
                w.Pos += to.normalized * Mathf.Min(speed * dt, to.magnitude);
                w.Pos.y = land.Height(w.Pos.x, w.Pos.z);
                yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                w.Phase = Mathf.Repeat(w.Phase + dt * speed / (w.Child ? 0.9f : 0.7f), 1);
                if (to.sqrMagnitude < 0.09f) { w.Goal = w.Pos; w.Wait = w.Child ? 1 + 5 * Noise.Pick(w.Seed, w.Walks + 90) : 3 + 9 * Noise.Pick(w.Seed, w.Walks + 90); }
            }
            else
            {
                w.Wait -= dt;
                w.Phase = Mathf.Repeat(w.Phase + dt * 0.5f, 1);
                // children stand still and look up at the giant in the sky
                if (w.Child && rig?.Head != null) { Vector3 up = rig.Head.position - w.Pos; yaw = Mathf.Atan2(up.x, up.z) * Mathf.Rad2Deg; }
                if (w.Wait <= 0 && to.sqrMagnitude <= 0.04f) w.Goal = Place(w);
            }
            w.Yaw = Mathf.MoveTowardsAngle(w.Yaw, yaw, 300 * dt);
            Put(w);
            if (w.Child) art.SetUnitAnimation(w.Shape.gameObject, walks ? Activity.Walk : Activity.Idle, w.Phase, Team.Player, 0);
            else if (walks) w.Shape.position += Vector3.up * (0.07f * Mathf.Abs(Mathf.Sin(w.Phase * Mathf.PI)));       // a small hop
        }

        // ---------- birds ----------

        void Birds()
        {
            var parent = store.Group("Birds");
            void Add(float x, float z, float radius, float height, float speed, int count, bool rests)
            {
                var f = new Flock { Nest = new Vector3(x, land.Surface(x, z), z), Radius = radius, Height = height, Speed = speed, Rests = rests, Up = rests ? 0 : 1, Birds = new Bird[count] };
                for (int i = 0; i < count; i++)
                {
                    int seed = flocks.Count * 40 + i;
                    var b = f.Birds[i] = new Bird { Shape = art.Create("nature.bird", parent).transform, Angle = Noise.Pick(seed, 1) * (rests ? 6.28f : 1.1f), Out = Mathf.Lerp(-0.3f, 0.3f, Noise.Pick(seed, 2)),
                        Lift = Mathf.Lerp(-4, 4, Noise.Pick(seed, 3)), Beat = Noise.Pick(seed, 4), Size = Mathf.Lerp(1.3f, 1.9f, Noise.Pick(seed, 5)) };
                    foreach (var r in b.Shape.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                    b.Shape.gameObject.SetActive(!rests);
                }
                flocks.Add(f);
            }
            Add(110, 128, 52, 27, 7, 6, false);
            Add(96, 40, 70, 44, 8, 5, false);
            if (land.HasLake) Add(land.Lake.X - 70, land.Lake.Z + 40, 60, 24, 7, 6, false);
            // these sit in the woods and are not seen until something frightens them
            if (land.Data != null) foreach (var wood in land.Data.Forests) Add(wood.Area.X, wood.Area.Z, 15, 24, 9, 8, true);
        }

        /// A gust or a noise at this place: birds of a wood near it rise.
        public void Startle(Vector3 at, float radius)
        {
            foreach (var f in flocks)
                if (f.Rests && new Vector2(at.x - f.Nest.x, at.z - f.Nest.z).magnitude < radius + 22) f.Up = Mathf.Max(f.Up, 0.02f) + (f.Up <= 0 ? 0 : 0.0001f);
            sailSpeed = 160;
        }

        public int BirdsFlying { get { int n = 0; foreach (var f in flocks) if (f.Up > 0) n += f.Birds.Length; return n; } }

        void Fly(Flock f, float dt)
        {
            // Up: 0 = in the trees. Startled birds climb for 3 s, circle for 14 s and come down in 5 s. Others always fly.
            float air = 1;
            if (f.Rests)
            {
                if (f.Up <= 0) return;
                f.Up += dt;
                air = Noise.Step(0, 3, f.Up) * (1 - Noise.Step(17, 22, f.Up));
                if (f.Up > 22) { f.Up = 0; foreach (var b in f.Birds) b.Shape.gameObject.SetActive(false); return; }
            }
            foreach (var b in f.Birds)
            {
                if (!b.Shape.gameObject.activeSelf) b.Shape.gameObject.SetActive(true);
                float r = f.Radius * (1 + b.Out) * (f.Rests ? 0.4f + 0.9f * air : 1);
                b.Angle += f.Speed / Mathf.Max(6, r) * dt;
                float up = f.Rests ? 5 + (f.Height + b.Lift) * air : f.Height + b.Lift + 3 * Mathf.Sin(b.Angle * 2 + b.Lift);
                Vector3 pos = f.Nest + new Vector3(Mathf.Cos(b.Angle) * r, up, Mathf.Sin(b.Angle) * r * 0.8f);
                var way = new Vector3(-Mathf.Sin(b.Angle), f.Rests && f.Up < 3 ? 0.7f : 0.05f * Mathf.Cos(b.Angle * 2), Mathf.Cos(b.Angle) * 0.8f);
                // they beat their wings for a while and then glide
                bool glides = !f.Rests && Mathf.Repeat(b.Angle + b.Beat, 1.3f) > 0.75f;
                b.Beat += dt * (glides ? 0 : 3.4f);
                float wing = glides ? 0.55f : 0.35f + 0.85f * Mathf.Sin(b.Beat * Mathf.PI * 2);
                b.Shape.SetPositionAndRotation(pos, Quaternion.LookRotation(way) * Quaternion.Euler(0, 0, 16));
                b.Shape.localScale = new Vector3(b.Size * (1.1f - 0.2f * Mathf.Abs(wing)), b.Size * wing, b.Size);
            }
        }

        public void Tick(float dt, IPlayerRig rig)
        {
            sailSpeed = Mathf.MoveTowards(sailSpeed, 28, dt * 30);
            if (sails != null) sails.Rotate(0, 0, sailSpeed * dt, Space.Self);
            foreach (var w in walkers) Walk(w, dt, rig);
            foreach (var f in flocks) Fly(f, dt);
        }
    }
}
