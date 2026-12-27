// Tunnels of the Dorrim and the old ways through the mountain: a mouth at both ends, earth that comes up while one is dug, and a light that
// runs along the ground while somebody is on his way below.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Passages
    {
        public const float MouthRadius = 3.2f;     // so near to a mouth a hand means it

        sealed class View { public int Id; public GameObject A, B; public float Dust, Open; public bool Seen; }

        readonly Field field; readonly List<View> all = new List<View>();
        public Passages(Field field) { this.field = field; }

        public int Shown => all.Count;
        /// A mouth near this point lights up in this frame: the hand would send people in there.
        public int Hovered;

        /// The open way whose mouth is near this point and that the player may use, or null.
        public PassageState At(V2 p, float radius = MouthRadius)
        {
            PassageState best = null; float most = radius;
            IReadOnlyList<PassageState> ways = field.Sim.Passages;
            for (int i = 0; i < ways.Count; i++)
            {
                PassageState w = ways[i];
                if (w.Team == Team.Enemy) continue;
                float d = Mathf.Min((w.A - p).Length, (w.B - p).Length);
                if (d < most) { most = d; best = w; }
            }
            return best;
        }

        public void Clear() { foreach (View v in all) Remove(v); all.Clear(); }
        static void Remove(View v) { if (v.A != null) Things.Remove(v.A); if (v.B != null) Things.Remove(v.B); }

        View Of(PassageState w)
        {
            for (int i = 0; i < all.Count; i++) if (all[i].Id == w.Id) return all[i];
            var v = new View { Id = w.Id, Open = w.Progress >= 1 ? 1 : 0 };
            V2 d = w.B - w.A; float turn = Mathf.Atan2(d.X, d.Z) * Mathf.Rad2Deg;
            // The mouths look away from each other: who comes out has the way behind him.
            v.A = Mouth(w.A, turn + 180); v.B = Mouth(w.B, turn);
            all.Add(v);
            return v;
        }

        GameObject Mouth(V2 at, float turn)
        {
            GameObject go = field.S.Art.Create("passage.mouth", field.Root);
            go.transform.SetPositionAndRotation(field.S.World.ToWorld(at), Quaternion.Euler(0, turn, 0));
            return go;
        }

        public void Tick(float dt, float time)
        {
            for (int i = 0; i < all.Count; i++) all[i].Seen = false;
            IReadOnlyList<PassageState> ways = field.Sim.Passages;
            bool near = field.S.Rig.Level != ViewLevel.Sky;
            for (int i = 0; i < ways.Count; i++)
            {
                PassageState w = ways[i];
                View v = Of(w);
                v.Seen = true;
                Vector3 a = field.S.World.ToWorld(w.A), b = field.S.World.ToWorld(w.B);
                v.Open = Mathf.MoveTowards(v.Open, w.Progress >= 1 ? 1 : 0, time * 1.5f);
                float half = 0.25f + 0.75f * v.Open;
                v.A.transform.localScale = new Vector3(1, half, 1);
                bool there = w.Progress >= 1;
                if (v.B.activeSelf != there) v.B.SetActive(there);
                if (there) v.B.transform.localScale = new Vector3(1, half, 1);
                Color32 color = w.Team == Team.Enemy ? Paint.Enemy : Paint.Copper;
                if (!there && time > 0)
                {
                    // The digger works from A to B: a line of loose earth follows him.
                    v.Dust -= time;
                    V2 at = w.A + (w.B - w.A) * w.Progress;
                    if (v.Dust <= 0)
                    {
                        v.Dust = 0.12f;
                        Vector3 p = field.S.World.ToWorld(at);
                        field.Effects.Dust(p, 0.9f, 4, Paint.Dust);
                        field.Effects.Burst(p, Paint.Wood, 3, 3.5f, 0.16f, 0.7f, 9, 0, Mark.Solid);
                    }
                    if (near) field.Marks.LineOnGround(w.A, at, 0.55f, 0, color.With(0.6f), 0.25f);
                    if (near) field.Marks.OnGround(at, 1.4f, color.With(0.9f), Mark.Ring, 1, 0.7f, 0.4f);
                }
                if (!near) continue;
                bool hot = Hovered == w.Id;
                if (there && w.Team != Team.Enemy)
                {
                    float glow = hot ? 0.95f : 0.35f;
                    field.Marks.OnGround(w.A, 2.6f, color.With(glow), Mark.Ring, 1, 0.86f, hot ? 0.8f : 0.3f);
                    field.Marks.OnGround(w.B, 2.6f, color.With(glow), Mark.Ring, 1, 0.86f, hot ? 0.8f : 0.3f);
                }
                if (hot || w.Inside > 0) field.Marks.LineOnGround(w.A, w.B, 0.3f, -field.Clock * 6, color.With(hot ? 0.7f : 0.45f), 0.6f);
            }
            for (int i = all.Count - 1; i >= 0; i--) if (!all[i].Seen) { Remove(all[i]); all.RemoveAt(i); }
            Hovered = 0;
        }
    }
}
