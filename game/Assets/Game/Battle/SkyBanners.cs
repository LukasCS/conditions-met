// From the sky level people are 2 cm small, so groups are shown as banners with their number (DESIGN.md 4.2). Pinch an own banner to take the group.
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class SkyBanners
    {
        const float Together = 22f, Tall = 0.075f, Again = 0.4f;      // world m, real m, s
        const int Most = 14;

        sealed class Group { public bool Used; public Team Team; public V2 At, Sum; public int Count, Soldiers; public GameObject Go; public Team GoTeam; public Label Text; public Item Item; public Vector3 Shown; public readonly List<int> Ids = new List<int>(); }

        readonly Field field; readonly Group[] groups = new Group[Most];
        readonly System.Action<Side, List<int>> select;
        float wait;

        public SkyBanners(Field field, System.Action<Side, List<int>> select)
        {
            this.field = field; this.select = select;
            for (int i = 0; i < Most; i++)
            {
                var g = groups[i] = new Group { Item = new Item() };
                g.Text = new Label(field.Root, 1, Paint.White); g.Text.Show(false);
                g.Item.Pinched = side => { if (g.Team == Team.Player) this.select(side, g.Ids); };
                field.Items.Add(g.Item);
            }
        }

        public int Shown { get { int n = 0; foreach (Group g in groups) if (g.Used) n++; return n; } }

        public void Tick(float dt)
        {
            bool on = field.S.Rig.Level == ViewLevel.Sky;
            wait -= dt;
            if (!on) { if (wait > -1000) { Hide(); wait = -1000; } return; }
            if (wait <= 0) { wait = Again; Gather(); }
            float scale = field.Scale, tall = Tall * scale;
            for (int i = 0; i < Most; i++)
            {
                Group g = groups[i];
                if (!g.Used) continue;
                Vector3 to = field.S.World.ToWorld(g.At);
                g.Shown = g.Shown == Vector3.zero ? to : Vector3.Lerp(g.Shown, to, 1 - Mathf.Exp(-dt * 5));
                float size = tall * (1 + 0.035f * Mathf.Min(g.Count, 20)) * (g.Item.Hovered ? 1.15f : 1);
                g.Go.transform.position = g.Shown; g.Go.transform.localScale = Vector3.one * size;
                Vector3 look = g.Shown - field.Eyes; look.y = 0;
                g.Go.transform.rotation = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity;
                g.Item.Active = g.Team == Team.Player; g.Item.At = g.Shown + Vector3.up * size * 0.7f; g.Item.Radius = size * 0.55f;
                g.Text.SetHeight(0.02f * scale);
                g.Text.T.position = g.Shown + g.Go.transform.rotation * new Vector3(0.3f, 0.7f, -0.12f) * size;
                g.Text.Face(field.Eyes);
                bool chosen = false;
                foreach (int id in g.Ids) if (field.Selected.Contains(id)) { chosen = true; break; }
                field.Marks.OnGround(new V2(g.Shown.x, g.Shown.z), Together * 0.42f, (chosen ? Paint.Gold : g.Team == Team.Enemy ? Paint.Enemy : Paint.Red).With(chosen ? 0.95f : 0.45f), Mark.Ring, 1, 0.86f, 0.4f, 0.6f);
            }
        }

        void Gather()
        {
            foreach (Group g in groups) { g.Used = false; g.Count = 0; g.Soldiers = 0; g.Sum = default; g.Ids.Clear(); }
            IReadOnlyList<UnitView> all = field.Units.All;
            for (int i = 0; i < all.Count; i++)
            {
                UnitView v = all[i];
                if (!v.There && (v.Held || !v.Alive || v.Team != Team.Player)) continue;
                V2 p = field.S.World.ToSim(v.Now);
                Group best = null; float most = Together;
                foreach (Group g in groups)
                {
                    if (!g.Used || g.Team != v.Team) continue;
                    float d = (g.Sum * (1f / g.Count) - p).Length;
                    if (d < most) { most = d; best = g; }
                }
                if (best == null)
                {
                    foreach (Group g in groups) if (!g.Used) { best = g; break; }
                    if (best == null) continue;
                    best.Used = true; best.Team = v.Team;
                }
                best.Sum += p; best.Count++;
                if (Facts.Soldier(v.Kind)) best.Soldiers++;
                best.Ids.Add(v.Id);
            }
            foreach (Group g in groups)
            {
                if (!g.Used) { if (g.Go != null) g.Go.SetActive(false); g.Text.Show(false); g.Item.Active = false; g.Shown = Vector3.zero; continue; }
                g.At = g.Sum * (1f / g.Count);
                if (g.Go == null || g.GoTeam != g.Team)
                {
                    if (g.Go != null) Things.Remove(g.Go);
                    g.Go = Kit.Banner(field.Root, g.Team == Team.Enemy ? Team3.Enemy : Team3.Own); g.GoTeam = g.Team;
                }
                g.Go.SetActive(true); g.Text.Show(true); g.Text.Set(g.Count.ToString());
            }
        }

        void Hide()
        {
            foreach (Group g in groups) { g.Used = false; g.Item.Active = false; g.Text.Show(false); if (g.Go != null) g.Go.SetActive(false); g.Shown = Vector3.zero; }
        }
    }
}
