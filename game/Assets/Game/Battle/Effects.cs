// Sparks, dust, arrows, wind, the meteor and birds. Only pictures: nothing here changes the war.
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Effects
    {
        struct Spark
        {
            public Vector3 Pos, Speed; public Color32 Color;
            public float Size, Grow, Age, Life, Fall, Drag, Glow; public Mark Mark; public bool Along;
        }
        struct Shot { public Vector3 From, To; public float Age, Life, High; public Missile Kind; public bool Used; public int Target; public GameObject Go; }
        struct Rock { public GameObject Go; public V2 Point; public Vector3 From, To; public float Age; public bool Used, Down; }
        struct Bird { public GameObject Go; public Vector3 Pos, Speed; public float Age, Phase; public bool Used; }

        public const float MeteorSeconds = 1.2f;
        const float BirdSeconds = 9f;

        readonly Field field;
        readonly Spark[] sparks = new Spark[900];
        readonly Shot[] shots = new Shot[96];
        readonly Rock[] rocks = new Rock[3];
        readonly Bird[] birds = new Bird[14];
        int nextSpark, nextShot, nextRock, nextBird;
        uint seed = 2463534242;

        // Areas on the ground that fade: burnt ground, the ring of a hit, the wind.
        struct Fading { public V2 Point, Direction; public float Radius, Age, Life, Grow, Glow; public Color32 Color; public Mark Mark; public bool Used; }
        readonly Fading[] fadings = new Fading[24];
        int nextFading;

        public Effects(Field field) { this.field = field; }

        float Rnd() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xFFFFFF) / 16777216f; }
        float Rnd(float a, float b) => a + (b - a) * Rnd();
        Vector3 RndBall() => new Vector3(Rnd(-1, 1), Rnd(-1, 1), Rnd(-1, 1));

        void Add(Spark s) { sparks[nextSpark] = s; nextSpark = (nextSpark + 1) % sparks.Length; }

        public void Burst(Vector3 at, Color32 color, int count, float speed, float size, float life, float fall = 6, float glow = 1, Mark mark = Mark.Spot, bool along = false)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = RndBall(); d.y = Mathf.Abs(d.y) * 1.2f;
                Add(new Spark { Pos = at + d * 0.2f, Speed = d * (speed * Rnd(0.5f, 1.1f)), Color = color, Size = size * Rnd(0.6f, 1.2f), Life = life * Rnd(0.6f, 1.1f),
                    Fall = fall, Drag = 1.5f, Glow = glow, Mark = mark, Along = along });
            }
        }

        public void Dust(Vector3 at, float wide, int count, Color32 color)
        {
            for (int i = 0; i < count; i++)
            {
                float turn = Rnd(0, 6.283f), r = Rnd(0.2f, 1f) * wide;
                var out1 = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                Add(new Spark { Pos = at + out1 * r + Vector3.up * Rnd(0.1f, 0.6f), Speed = out1 * Rnd(0.4f, 1.6f) + Vector3.up * Rnd(0.3f, 1.2f), Color = color.With(0.5f),
                    Size = Rnd(0.5f, 1.1f) * (0.4f + wide * 0.25f), Grow = 0.9f, Life = Rnd(0.7f, 1.5f), Drag = 2f, Mark = Mark.Spot });
            }
        }

        public void Smoke(Vector3 at, float size, Color32 color, float alpha)
        {
            Vector3 blow = field.WindNow * 0.9f;
            Add(new Spark { Pos = at, Speed = new Vector3(Rnd(-0.15f, 0.15f), Rnd(1.0f, 1.5f), Rnd(-0.15f, 0.15f)) + blow, Color = color.With(alpha), Size = size, Grow = size * 0.6f,
                Life = Rnd(2.6f, 3.8f), Drag = 0.15f, Mark = Mark.Spot });
        }

        public void Flame(Vector3 at, float size)
        {
            Add(new Spark { Pos = at + RndBall() * (size * 0.6f), Speed = new Vector3(0, Rnd(1.2f, 2.4f), 0), Color = Rnd() < 0.5f ? Paint.Fire : Paint.Warm, Size = size * Rnd(0.5f, 1f),
                Grow = -size * 0.6f, Life = Rnd(0.35f, 0.7f), Glow = 0.85f, Mark = Mark.Spot });
        }

        public void Mote(Vector3 at, Color32 color, float size, float rise, float life)
            => Add(new Spark { Pos = at, Speed = new Vector3(Rnd(-0.2f, 0.2f), rise, Rnd(-0.2f, 0.2f)), Color = color, Size = size, Life = life, Glow = 1, Mark = Mark.Spot });

        public void Fade(V2 point, float radius, float life, Color32 color, Mark mark, float grow = 0, float glow = 0, V2 direction = default)
        {
            fadings[nextFading] = new Fading { Point = point, Radius = radius, Life = life, Color = color, Mark = mark, Grow = grow, Glow = glow, Direction = direction, Used = true };
            nextFading = (nextFading + 1) % fadings.Length;
        }

        // ---- the three powers ----

        /// push = how far enemies are thrown (8 m, or 16 m with Storm Sovereign).
        public void Wind(V2 origin, V2 direction, float length, float push)
        {
            Vector3 way = new Vector3(direction.X, 0, direction.Z).normalized, side = new Vector3(way.z, 0, -way.x);
            float strength = push / 8f;
            for (int i = 0; i < 110; i++)
            {
                float turn = Rnd(-0.5f, 0.5f), start = Rnd(0, 0.45f) * length;
                Vector3 d = (way + side * turn * 1.05f).normalized;
                Vector3 p = field.S.World.ToWorld(origin) + d * start + Vector3.up * Rnd(0.3f, 2.6f);
                Add(new Spark { Pos = p, Speed = d * Rnd(16f, 30f) * Mathf.Sqrt(strength), Color = Paint.Wind.With(Rnd(0.35f, 0.85f)), Size = Rnd(0.10f, 0.24f),
                    Life = Rnd(0.4f, 0.8f), Drag = 1.6f, Glow = 0.8f, Mark = Mark.Streak, Along = true, Age = -Rnd(0, 0.18f) });
            }
            for (int i = 0; i < 40; i++)      // leaves and dust that the wind takes along
            {
                Vector3 d = (way + side * Rnd(-0.5f, 0.5f)).normalized;
                Vector3 p = field.S.World.ToWorld(origin) + d * Rnd(0.1f, 0.8f) * length + Vector3.up * Rnd(0.1f, 0.8f);
                Add(new Spark { Pos = p, Speed = d * Rnd(6f, 13f) + Vector3.up * Rnd(1.5f, 5f), Color = Rnd() < 0.5f ? new Color32(0x7F, 0xB0, 0x4C, 255) : new Color32(0xD8, 0x9A, 0x3C, 255),
                    Size = Rnd(0.09f, 0.17f), Life = Rnd(0.8f, 1.6f), Fall = 3.5f, Drag = 1.2f, Mark = Mark.Solid });
            }
            Fade(origin, length, 0.55f, Paint.Wind.With(0.8f), Mark.WindCone, 0, 0.7f, direction);
        }

        public void Heal(V2 point, float radius, float dt)
        {
            float n = dt * 60;
            for (float i = Rnd(); i < n; i++)
            {
                float turn = Rnd(0, 6.283f), r = Mathf.Sqrt(Rnd()) * radius;
                Vector3 p = field.S.World.ToWorld(new V2(point.X + Mathf.Sin(turn) * r, point.Z + Mathf.Cos(turn) * r));
                Mote(p + Vector3.up * 0.2f, Paint.Heal, Rnd(0.10f, 0.22f), Rnd(1.0f, 2.4f), Rnd(0.8f, 1.5f));
            }
        }

        public void Meteor(V2 point)
        {
            ref Rock r = ref rocks[nextRock];
            nextRock = (nextRock + 1) % rocks.Length;
            if (r.Go == null) { r.Go = field.S.Art.Create("prop.meteor", field.Root); r.Go.transform.localScale = Vector3.one * 2.2f; }
            r.Go.SetActive(true);
            r.Point = point; r.Age = 0; r.Used = true; r.Down = false;
            r.To = field.S.World.ToWorld(point);
            // It comes from in front of the player, high up, so he sees the whole way.
            Vector3 ahead = r.To - field.Eyes; ahead.y = 0;
            ahead = ahead.sqrMagnitude < 1 ? Vector3.forward : ahead.normalized;
            r.From = r.To + ahead * 28 + Vector3.up * 62;
        }

        public void Birds(V2 from)
        {
            Vector3 p = field.S.World.ToWorld(from);
            for (int i = 0; i < 9; i++)
            {
                ref Bird b = ref birds[nextBird];
                nextBird = (nextBird + 1) % birds.Length;
                if (b.Go == null) b.Go = field.S.Art.Create("nature.bird", field.Root);
                b.Go.SetActive(true);
                b.Used = true; b.Age = -i * 0.12f; b.Phase = Rnd();
                b.Pos = p + new Vector3(Rnd(-7, 7), 5, Rnd(-7, 7));
                Vector3 home = new Vector3(60, 0, 60) - p; home.y = 0;
                b.Speed = (home.normalized + RndBall() * 0.35f) * 9f; b.Speed.y = Rnd(3.5f, 5.5f);
            }
        }

        /// Arrow, stone, bolt, thorn or boulder from one point to another. target = unit id, so a moving target is still hit; -1 = none.
        /// Boulders, bolts and thorns are few and big, so they are models; arrows and small stones are drawn with the sparks.
        readonly System.Collections.Generic.Stack<GameObject>[] ammo = { new System.Collections.Generic.Stack<GameObject>(), new System.Collections.Generic.Stack<GameObject>(), new System.Collections.Generic.Stack<GameObject>() };
        static int Box(Missile kind) => kind == Missile.Boulder ? 0 : kind == Missile.Bolt ? 1 : kind == Missile.Thorn ? 2 : -1;
        GameObject Take(Missile kind)
        {
            int box = Box(kind);
            if (box < 0) return null;
            GameObject go = ammo[box].Count > 0 ? ammo[box].Pop() : field.S.Art.Create(box == 0 ? "prop.boulder" : box == 1 ? "prop.bolt" : "prop.thorn", field.Root);
            go.SetActive(true);
            return go;
        }
        void Lay(ref Shot s) { if (s.Go == null) return; s.Go.SetActive(false); ammo[Box(s.Kind)].Push(s.Go); s.Go = null; }

        public void Shoot(Vector3 from, Vector3 to, int target, Missile kind)
        {
            Lay(ref shots[nextShot]);
            float way = Vector3.Distance(from, to);
            shots[nextShot] = new Shot { From = from, To = to, Life = Mathf.Max(0.15f, way / 28f), High = way * (kind == Missile.Boulder ? 0.24f : kind == Missile.Bolt ? 0.05f : 0.12f), Kind = kind, Target = target, Used = true, Go = Take(kind) };
            nextShot = (nextShot + 1) % shots.Length;
        }

        // ---- every frame ----

        public void Draw(float dt)
        {
            QuadBatch air = field.Air;
            Vector3 eyes = field.Eyes;
            Transform head = field.S.Rig.Head;
            Vector3 right = head.right, up = head.up;

            for (int i = 0; i < sparks.Length; i++)
            {
                ref Spark s = ref sparks[i];
                if (s.Life <= 0) continue;
                s.Age += dt;
                if (s.Age >= s.Life) { s.Life = 0; continue; }
                if (s.Age < 0) continue;
                float keep = Mathf.Exp(-s.Drag * dt);
                s.Speed *= keep; s.Speed.y -= s.Fall * dt;
                s.Pos += s.Speed * dt;
                s.Size += s.Grow * dt;
                if (s.Size <= 0) { s.Life = 0; continue; }
                float t = s.Age / s.Life, alpha = s.Color.a / 255f * Mathf.Min(1, t * 6) * (1 - t);
                Color32 c = s.Color.With(alpha);
                if (s.Along)
                {
                    Vector3 way = s.Speed * 0.05f;
                    if (way.magnitude < s.Size * 2) way = way.normalized * s.Size * 2;
                    Vector3 side = Vector3.Cross(way, s.Pos - eyes).normalized * s.Size;
                    air.Plane(s.Pos, side, way, c, s.Mark, 0, 0, s.Glow);
                }
                else if (s.Mark == Mark.Solid)
                {
                    float spin = s.Age * 9 + i;
                    Vector3 x = (right * Mathf.Cos(spin) + up * Mathf.Sin(spin)) * s.Size, y = (up * Mathf.Cos(spin) - right * Mathf.Sin(spin)) * s.Size * 0.6f;
                    air.Plane(s.Pos, x, y, c, s.Mark, 0, 0, s.Glow);
                }
                else air.Plane(s.Pos, right * s.Size, up * s.Size, c, s.Mark, 0, 0, s.Glow);
            }

            for (int i = 0; i < shots.Length; i++)
            {
                ref Shot s = ref shots[i];
                if (!s.Used) continue;
                s.Age += dt;
                if (s.Target >= 0 && field.Units.Centre(s.Target, out Vector3 now)) s.To = now;
                float t = s.Age / s.Life;
                if (t >= 1)
                {
                    s.Used = false; Lay(ref s);
                    if (s.Kind == Missile.Boulder) { Dust(s.To, 1.6f, 14, Paint.Dust); Burst(s.To, Paint.Stone, 12, 6, 0.2f, 0.9f, 12, 0, Mark.Solid); }
                    continue;
                }
                Vector3 p = Way(s, t), q = Way(s, Mathf.Min(1, t + 0.06f));
                Vector3 along = (q - p).normalized;
                if (s.Go != null)
                {
                    Quaternion turn = along == Vector3.zero ? Quaternion.identity : Quaternion.LookRotation(along);
                    if (s.Kind == Missile.Boulder) turn *= Quaternion.Euler(s.Age * 420, 0, 0);
                    s.Go.transform.SetPositionAndRotation(p, turn);
                    continue;
                }
                if (s.Kind == Missile.Stone) { air.Plane(p, right * 0.16f, up * 0.16f, new Color32(0x70, 0x68, 0x62, 255), Mark.Ring, 1, 0); continue; }
                Vector3 side = Vector3.Cross(along, p - eyes).normalized * 0.05f;
                air.Plane(p, side, along * 0.45f, Paint.Wood, Mark.Solid);
                air.Plane(p - along * 0.4f, side * 2.2f, along * 0.1f, Paint.White, Mark.Solid);
            }

            for (int i = 0; i < rocks.Length; i++)
            {
                ref Rock r = ref rocks[i];
                if (!r.Used) continue;
                r.Age += dt;
                float t = r.Age / MeteorSeconds;
                if (t < 1)
                {
                    Vector3 p = Vector3.Lerp(r.From, r.To, t * t * 0.5f + t * 0.5f);
                    r.Go.transform.position = p;
                    r.Go.transform.rotation = Quaternion.LookRotation(r.To - r.From);
                    Vector3 back = (r.From - r.To).normalized;
                    for (int k = 0; k < 4; k++)
                    {
                        Flame(p + back * (k * 0.7f), 1.5f);
                        if (k == 0) Add(new Spark { Pos = p + back * 2.4f, Speed = back * 2, Color = Paint.Smoke.With(0.5f), Size = 1.2f, Grow = 1.2f, Life = 1.2f, Drag = 1, Mark = Mark.Spot });
                    }
                    field.Marks.OnGround(r.Point, 6, Paint.Fire.With(0.35f + 0.5f * t), Mark.Area, 1.4f, 1, 0.5f);
                }
                else if (!r.Down)
                {
                    r.Down = true;
                    r.Go.SetActive(false); r.Used = false;
                    Vector3 p = r.To + Vector3.up * 0.4f;
                    Add(new Spark { Pos = p + Vector3.up * 1.5f, Color = Paint.Warm, Size = 10, Grow = -14, Life = 0.4f, Glow = 1, Mark = Mark.Spot });
                    Burst(p, Paint.Fire, 90, 15, 1.0f, 1.0f, 12);
                    Burst(p, Paint.Warm, 60, 21, 0.24f, 1.4f, 18, 1, Mark.Streak, true);
                    Burst(p, new Color32(0x4A, 0x36, 0x2C, 255), 34, 14, 0.32f, 1.7f, 16, 0, Mark.Solid);
                    Dust(p, 6.5f, 60, Paint.Dust);
                    for (int k = 0; k < 16; k++)       // a column of smoke stays over the place for a while
                        Add(new Spark { Pos = p + new Vector3(Rnd(-1.4f, 1.4f), k * 0.35f, Rnd(-1.4f, 1.4f)), Speed = new Vector3(0, Rnd(2.5f, 5.5f), 0) + field.WindNow, Color = Paint.Smoke.With(0.6f),
                            Size = Rnd(1.0f, 1.8f), Grow = 1.1f, Life = Rnd(1.6f, 3.2f), Drag = 0.7f, Mark = Mark.Spot });
                    Fade(r.Point, 2, 0.45f, Paint.Warm, Mark.Ring, 26, 1);
                    Fade(r.Point, 5.2f, 14, new Color32(0x2A, 0x1C, 0x18, 215), Mark.Spot);
                    field.S.Audio.Play("power.meteor", p);
                }
            }

            for (int i = 0; i < fadings.Length; i++)
            {
                ref Fading f = ref fadings[i];
                if (!f.Used) continue;
                f.Age += dt; f.Radius += f.Grow * dt;
                float t = f.Age / f.Life;
                if (t >= 1) { f.Used = false; continue; }
                Color32 c = f.Color.With(f.Color.a / 255f * (1 - t * t));
                if (f.Mark == Mark.WindCone) field.Marks.ConeOnGround(f.Point, f.Direction, f.Radius, 30, c, f.Glow);
                else field.Marks.OnGround(f.Point, f.Radius, c, f.Mark, 1, f.Grow > 10 ? 0.92f : 0.8f, f.Glow);
            }

            for (int i = 0; i < birds.Length; i++)
            {
                ref Bird b = ref birds[i];
                if (!b.Used) continue;
                b.Age += dt;
                if (b.Age < 0) continue;
                if (b.Age > BirdSeconds) { b.Used = false; b.Go.SetActive(false); continue; }
                b.Speed.y = Mathf.MoveTowards(b.Speed.y, 0.6f, dt * 0.7f);
                b.Pos += b.Speed * dt;
                b.Go.transform.SetPositionAndRotation(b.Pos, Quaternion.LookRotation(b.Speed));
                field.S.Art.SetUnitAnimation(b.Go, Activity.Walk, Mathf.Repeat(b.Phase + b.Age * 3.2f, 1), Team.Neutral, 0);
            }
        }

        static Vector3 Way(in Shot s, float t) => Vector3.Lerp(s.From, s.To, t) + Vector3.up * (s.High * 4 * t * (1 - t));

        /// Forgets everything that is in the air (after a return).
        public void Clear()
        {
            System.Array.Clear(sparks, 0, sparks.Length);
            for (int i = 0; i < shots.Length; i++) Lay(ref shots[i]);
            System.Array.Clear(shots, 0, shots.Length);
            System.Array.Clear(fadings, 0, fadings.Length);
            for (int i = 0; i < rocks.Length; i++) { if (rocks[i].Go != null) rocks[i].Go.SetActive(false); rocks[i].Used = false; }
            for (int i = 0; i < birds.Length; i++) { if (birds[i].Go != null) birds[i].Go.SetActive(false); birds[i].Used = false; }
        }

        public int AliveSparks { get { int n = 0; foreach (var s in sparks) if (s.Life > 0) n++; return n; } }
    }
}
