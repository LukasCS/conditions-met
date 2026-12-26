using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Story
{
    /// What each gift does, shown on the grass below the shrine in about four seconds. Played with the real models, not with the rules.
    internal sealed class GiftDemos
    {
        const float Yaw = 119, Away = 25;
        readonly Services s;
        readonly Transform parent;
        readonly List<Actor> actors = new List<Actor>();
        readonly List<GameObject> things = new List<GameObject>();
        readonly List<Sequence> running = new List<Sequence>();
        GlowPoints lights;
        GameObject root;
        float dt, age;
        System.Action each;

        public GiftDemos(Services services, Transform parent) { s = services; this.parent = parent; }

        public GiftKind Now { get; private set; }

        public void Play(GiftKind kind)
        {
            if (Now == kind) return;
            Stop();
            Now = kind; age = 0;
            root = new GameObject("Demonstration");
            root.transform.SetParent(parent, false);
            lights = new GlowPoints(root.transform);
            Run(Whole(kind));
        }

        public void Stop()
        {
            running.Clear(); each = null;
            foreach (var a in actors) a.Kill();
            actors.Clear(); things.Clear();
            lights?.Kill(); lights = null;
            if (root != null) Look.Kill(root);
            root = null;
            Now = GiftKind.None;
        }

        public void Tick(float deltaTime)
        {
            dt = deltaTime; age += dt;
            for (int i = running.Count - 1; i >= 0; i--)
            {
                running[i].Tick(dt);
                if (i < running.Count && running[i].Finished) running.RemoveAt(i);
            }
            if (Now == GiftKind.None) return;
            foreach (var a in actors) a.Tick(dt);
            each?.Invoke();
            for (int i = lights.All.Count - 1; i >= 0; i--)
            {
                var p = lights.All[i];
                p.At += p.Speed * dt;
                if (p.Age <= 0) continue;          // stays until its scene changes it
                p.Age -= dt;
                p.Power *= Mathf.Exp(-dt * 1.6f);
                if (p.Age <= 0) lights.All.RemoveAt(i);
            }
            lights.Draw(s.Rig.Head.position);
        }

        void Run(IEnumerator e) => running.Add(new Sequence(e));

        IEnumerator Whole(GiftKind kind)
        {
            switch (kind)
            {
                case GiftKind.StormSovereign: yield return Storm(); break;
                case GiftKind.HandsOfPlenty: yield return Plenty(); break;
                case GiftKind.LegionsCall: yield return Legion(); break;
                case GiftKind.DivineBulwark: yield return Bulwark(); break;
                case GiftKind.AvatarOfWar: yield return Avatar(); break;
                case GiftKind.ChronoVeil: yield return Chrono(); break;
                case GiftKind.OathOfRebirth: yield return Oath(); break;
            }
            yield return 1.2f;
            Stop();
        }

        // ---------------------------------------------------------------- helpers: x = to the right, y = away from the player

        static Vector2 At(float x, float y) => ShrineSet.At(Yaw, Away) + ShrineSet.Flat(Yaw + 90) * x + ShrineSet.Flat(Yaw) * y;
        Vector3 Ground(float x, float y, float up = 0) { Vector2 p = At(x, y); return s.World.ToWorld(new V2(p.x, p.y)) + Vector3.up * up; }
        Vector3 Out => Look.Yaw(Yaw);

        Actor Add(UnitKind kind, Team team, float x, float y, float yaw)
        {
            var a = new Actor(s, root.transform, kind, team, At(x, y), yaw);
            actors.Add(a);
            return a;
        }

        GameObject Thing(string id, float x, float y, float yaw, float size = 1)
        {
            GameObject go = s.Art.Create(id, root.transform);
            go.transform.SetPositionAndRotation(Ground(x, y), Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * size;
            things.Add(go);
            return go;
        }

        void Spark(Vector3 at, Vector3 speed, float size, Color colour, float seconds, float power = 1)
        {
            var p = lights.Add(at, size, colour, power);
            p.Speed = speed; p.Age = seconds;
        }

        void Burst(Vector3 at, Color colour, int count, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f, h = 0.4f + (i * 0.37f) % 1;
                Spark(at, new Vector3(Mathf.Cos(a), h, Mathf.Sin(a)) * speed, size, colour, 1.1f);
            }
        }

        IEnumerator Over(float seconds, System.Action<float> set)
        {
            for (float t = 0; t < seconds; t += dt) { set(t / seconds); yield return null; }
            set(1);
        }

        IEnumerator Arrive(Actor a, Color colour)
        {
            Burst(a.World + Vector3.up * 0.8f, colour, 7, 1.2f, 0.35f);
            yield return Over(0.25f, k => a.Go.transform.localScale = Vector3.one * Mathf.Max(0.01f, Look.Smooth(k)));
        }

        // ---------------------------------------------------------------- the seven

        /// Two gusts soon after each other, each twice as far as wind goes without the gift.
        IEnumerator Storm()
        {
            var foes = new List<Actor>();
            for (int i = 0; i < 5; i++) foes.Add(Add(UnitKind.Skrit, Team.Enemy, (i - 2) * 1.7f, i % 2 * 1.4f - 1, Yaw + 180));
            foreach (var f in foes) Run(Arrive(f, Look.Violet));
            yield return 0.6f;
            for (int gust = 0; gust < 2; gust++)
            {
                Vector3 way = gust == 0 ? Out : Quaternion.Euler(0, 75, 0) * Out;
                Vector3 from = gust == 0 ? Ground(0, -5, 1) : Middle(foes) - way * 5 + Vector3.up;
                s.Audio.Play("power.wind", from, 0.9f);
                if (s.World is IValleyMood mood) mood.Gust(from, way, 12);
                for (int i = 0; i < 46; i++)
                    Spark(from + Vector3.Cross(Vector3.up, way) * ((i * 0.618f % 1 - 0.5f) * 8) + Vector3.up * (i * 0.37f % 1 * 2.2f - 0.6f) - way * (i % 5), way * (13 + i % 7), 0.28f, Look.Wind, 1.3f, 0.7f);
                var start = new Vector2[foes.Count];
                for (int i = 0; i < foes.Count; i++) { start[i] = foes[i].At; foes[i].Do = Activity.Stunned; foes[i].Flash = 1; }
                yield return Over(1.15f, k =>
                {
                    float e = 1 - (1 - k) * (1 - k);
                    for (int i = 0; i < foes.Count; i++)
                    {
                        foes[i].At = start[i] + new Vector2(way.x, way.z) * (16 * (gust == 0 ? 1 : 0.7f) * e);
                        foes[i].Lift = Mathf.Sin(k * Mathf.PI) * (1.6f + i * 0.2f);
                    }
                });
                yield return 0.35f;
            }
        }

        static Vector3 Middle(List<Actor> list)
        {
            Vector3 m = Vector3.zero;
            foreach (var a in list) m += a.World;
            return m / list.Count;
        }

        /// Two people at the same work. The right one has the gift: her pile grows twice as fast.
        IEnumerator Plenty()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Thing("nature.gold", side * 3f, 1.6f, Yaw + 180, 0.8f);
                Actor a = Add(UnitKind.Villager, Team.Player, side * 3f, 0f, Yaw);
                a.Do = Activity.Gather; a.Pace = side > 0 ? 2 : 1; a.Phase = 0;
                Run(Pile(side, side > 0 ? 0.6f : 1.2f));
            }
            Actor blessed = actors[1];
            each = () => { if (age % 0.12f < dt) Spark(blessed.World + new Vector3(Mathf.Sin(age * 9) * 0.5f, 1.3f, Mathf.Cos(age * 9) * 0.5f), Vector3.up * 0.6f, 0.22f, Look.Gold, 0.9f, 0.8f); };
            yield return 4.6f;
        }

        IEnumerator Pile(int side, float every)
        {
            for (int n = 0; n < (side > 0 ? 7 : 3); n++)
            {
                yield return every;
                int level = n < 4 ? 0 : n < 6 ? 1 : 2, inLevel = n < 4 ? n : n < 6 ? n - 4 : 0;
                var log = new Shape().Box(new Vector3(0, 0.14f, 0), new Vector3(0.62f, 0.26f, 0.26f), Look.Lin("#E8B93C"), 0.05f).Make("Gold bar", root.transform, Look.Painted);
                Vector3 to = Ground(side * 3f + 1.5f * side - 0.35f * (level == 0 ? inLevel % 2 * 2 - 1 : 0) * 1.0f, -0.6f - (level == 0 ? inLevel / 2 * 0.32f : 0.16f), level * 0.27f);
                Vector3 from = Ground(side * 3f, 0.9f, 0.9f);
                log.transform.rotation = Quaternion.Euler(0, Yaw, 0);
                s.Audio.Play("work.gold", to, 0.5f);
                Run(Over(0.35f, k => log.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.7f));
            }
        }

        /// The horn. Eight soldiers and four archers come out of the light.
        IEnumerator Legion()
        {
            s.Audio.Play("horn.age", Ground(0, -2, 1), 0.9f);
            yield return 0.4f;
            for (int i = 0; i < 12; i++)
            {
                bool archer = i >= 8;
                float x = archer ? (i - 9.5f) * 2f : (i % 4 - 1.5f) * 2f, y = archer ? 3.8f : i / 4 * 1.9f;
                Actor a = Add(archer ? UnitKind.Archer : UnitKind.Swordsman, Team.Player, x, y, Yaw + 180);
                Run(Arrive(a, Look.Gold));
                yield return 0.16f;
            }
            yield return 0.6f;
            foreach (var a in actors) { a.Do = Activity.Attack; a.Phase = 0.3f; a.Holds = true; }
            s.Audio.Play("unit.hello", Ground(0, 0), 1);
            yield return 1.2f;
            foreach (var a in actors) { a.Do = Activity.Idle; a.Holds = false; }
        }

        /// A house under a troll. Three rings are its three healths; without the gift it would have one.
        IEnumerator Bulwark()
        {
            GameObject house = Thing("building.house.1", 1.5f, 3, Yaw);
            Actor troll = Add(UnitKind.Troll, Team.Enemy, -4.6f, 1.5f, Yaw + 80);
            Run(Arrive(troll, Look.Violet));
            var shields = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                shields[i] = new Shape().Arc(4.3f + i * 0.6f, 0.24f, 1, Look.Lin("#FFD98C"), 72).Arc(4.3f + i * 0.6f, 0.07f, 1, Color.white, 72).Make("Shield", root.transform, new Material(Look.Glow), false);
                // Arcs of light that stand over the house, turned to the player.
                shields[i].transform.SetPositionAndRotation(house.transform.position - Out * 1.5f + Vector3.up * 0.3f, Quaternion.Euler(0, Yaw, 0));
            }
            yield return 0.4f;
            for (int hit = 2; hit >= 1; hit--)
            {
                troll.Do = Activity.Attack; troll.Phase = 0;
                yield return 0.55f;
                s.Audio.Play("hit.stone", house.transform.position, 1);
                Burst(house.transform.position + Quaternion.Euler(0, Yaw, 0) * new Vector3(-3, 1.8f, 0), Look.Warm, 14, 3.4f, 0.4f);
                Material m = shields[hit].GetComponent<MeshRenderer>().sharedMaterial;
                Run(Over(0.7f, k => m.SetColor("_Color", Color.white * (1 - k))));
                ShaderNames.SetLook(house, 0.4f, 0, Color.white);
                yield return 0.2f;
                ShaderNames.SetLook(house, 0, 0, Color.white);
                yield return 0.75f;
            }
            troll.Do = Activity.Stunned;
            yield return 0.9f;
            foreach (var g in shields) Look.Kill(g.GetComponent<MeshRenderer>().sharedMaterial);
        }

        /// The Avatar grows with the level and copies the main hand.
        IEnumerator Avatar()
        {
            Actor a = Add(UnitKind.Avatar, Team.Player, 0, 0, Yaw + 180);
            a.Go.transform.localScale = Vector3.one * 0.01f;
            Burst(a.World + Vector3.up, Look.Gold, 16, 2.4f, 0.5f);
            s.Audio.Play("horn.age", a.World, 0.5f);
            float size = 0.7f;
            Run(Over(0.4f, k => a.Go.transform.localScale = Vector3.one * Mathf.Max(0.01f, size * k)));
            yield return 0.6f;
            a.Do = Activity.Attack; a.Holds = true;
            each = () =>
            {
                // His arm is as high as the main hand of the player.
                IHand hand = s.Settings.LeftHanded ? s.Hands.Left : s.Hands.Right;
                float high = Mathf.InverseLerp(-0.55f, -0.05f, (hand.Palm.position.y - s.Rig.Head.position.y) / s.Rig.Scale);
                a.Phase = Mathf.Lerp(a.Phase, 0.36f * high, 1 - Mathf.Exp(-dt * 9));
            };
            for (int level = 0; level < 3; level++)
            {
                float from = size, to = size + 0.24f;
                Vector3 feet = a.World;
                for (int i = 0; i < 18; i++) { float w = i * Mathf.PI / 9; Spark(feet + new Vector3(Mathf.Cos(w), 0.1f, Mathf.Sin(w)) * 1.1f, Vector3.up * 2.4f, 0.3f, Look.Gold, 1f, 0.8f); }
                yield return Over(0.45f, k => a.Go.transform.localScale = Vector3.one * (size = Mathf.Lerp(from, to, Look.Smooth(k))));
                yield return 0.7f;
            }
            yield return 0.8f;
        }

        /// Raiders run. In the golden dust they are 35 % slower.
        IEnumerator Chrono()
        {
            var foes = new List<Actor>();
            for (int i = 0; i < 4; i++)
            {
                Actor f = Add(UnitKind.Skrit, Team.Enemy, -9 - i % 2 * 1.5f, i * 1.6f - 2.4f, Yaw + 90);
                f.Speed = 4.4f;
                f.Walk(new[] { At(12, i * 1.6f - 2.4f) });
                foes.Add(f);
            }
            var random = new System.Random(4);
            for (int i = 0; i < 70; i++)
            {
                var p = lights.Add(Ground(1.5f + (float)random.NextDouble() * 9 - 3, (float)random.NextDouble() * 7 - 3.5f, 0.1f + (float)random.NextDouble() * 2.4f), 0.10f + 0.16f * (float)random.NextDouble(), Look.Gold, 0);
                p.Speed = new Vector3(0, -0.12f, 0);
            }
            each = () =>
            {
                for (int i = 0; i < lights.All.Count; i++) lights.All[i].Power = Mathf.Min(1, age * 1.2f) * (0.35f + 0.3f * Mathf.Sin(age * 1.5f + i));
                foreach (var f in foes)
                {
                    float x = Vector2.Dot(f.At - At(0, 0), ShrineSet.Flat(Yaw + 90));
                    float want = x > -1.5f ? 0.65f : 1;
                    f.Pace = Mathf.MoveTowards(f.Pace, want, dt * 1.6f);
                }
            };
            yield return 0.2f;
            s.Audio.Play("power.heal", Ground(0, 0), 0.6f);
            yield return 4.6f;
        }

        /// A soldier falls, a small flame, and he stands up again. Once.
        IEnumerator Oath()
        {
            Actor foe = Add(UnitKind.GorrakWarrior, Team.Enemy, 1.5f, 0.4f, Yaw - 90), own = Add(UnitKind.Swordsman, Team.Player, -0.6f, 0, Yaw + 90);
            Run(Arrive(foe, Look.Violet)); Run(Arrive(own, Look.Gold));
            yield return 0.4f;
            foe.Do = Activity.Attack; foe.Phase = 0;
            yield return 0.55f;
            s.Audio.Play("hit.blade", own.World, 0.9f);
            own.Flash = 1; own.Do = Activity.Dying; own.Phase = 0;
            s.Audio.Play("unit.fall", own.World, 0.7f);
            yield return 0.6f;
            foe.Do = Activity.Idle; foe.Holds = false;
            yield return 0.5f;
            var flame = lights.Add(own.World + Vector3.up * 0.5f, 0.1f, Look.Fire, 0);
            yield return Over(0.6f, k => { flame.Power = k; flame.Size = 0.3f + 0.6f * k; flame.At = own.World + Vector3.up * (0.4f + 0.5f * k); });
            s.Audio.Play("power.heal", own.World, 0.9f);
            Burst(own.World + Vector3.up * 0.6f, Look.Fire, 16, 1.8f, 0.4f);
            own.Holds = true;
            yield return Over(0.75f, k => { own.Phase = 1 - Look.Smooth(k); flame.Power = 1 - k; });
            own.Holds = false; own.Do = Activity.Attack; own.Phase = 0;
            yield return 0.55f;
            s.Audio.Play("hit.blade", foe.World, 0.9f);
            foe.Flash = 1; foe.Do = Activity.Dying; foe.Phase = 0;
            yield return 0.55f;
            own.Do = Activity.Idle;
            yield return 0.6f;
        }
    }
}
