using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Story
{
    /// What S8 to S10 share: the shrine at human size.
    internal abstract class ShrineStage : StoryStage
    {
        protected ShrineSet Shrine;
        protected ShrineStage(string id, Shared shared) : base(id, shared) { }

        protected Vector3 Eyes => S.Rig.Head.position;
        protected bool Arrived { get; private set; }

        /// Returns true when the shrine was built now. Then the player is put there in the dark.
        protected bool NeedShrine()
        {
            bool made = Shared.Shrine == null;
            Arrived = made || S.Rig.Level != ViewLevel.Human;
            if (Arrived) S.Rig.SetDarkness(1);
            Vector3 before = S.Rig.Head.position;
            Shrine = Shared.NeedShrine(S);
            HideHeroHands(false);
            S.Audio.SetLoop(SoundIds.Muffled, false);
            S.Audio.SetLoop("amb.valley", true, 0.45f);
            if (!Arrived) return false;
            S.Rig.Blink(StandAt, ShrineSet.Facing, ViewLevel.Human);
            // The lights of the letters stay where he sees them.
            if (Shared.Stars != null)
            {
                float turn = ShrineSet.Facing - starsYaw;
                Shared.Stars.Go.transform.SetPositionAndRotation(S.Rig.Head.position + (Shared.Stars.Go.transform.position - before), Quaternion.Euler(0, turn, 0));
            }
            Shrine.Gaze(() => S.Rig.Head.position);
            return true;
        }

        float starsYaw;
        /// Direction he looked before he was brought here.
        protected void KeepYaw() => starsYaw = Look.YawOf(S.Rig.Head.forward);

        protected Vector3 StandAt => new Vector3(Shrine.Centre.x, Shrine.Centre.y, Shrine.Centre.z);

        /// Ysmere speaks: her hands and mouth move while the line runs.
        protected IEnumerator She(string line, float pause = 0.8f)
        {
            Shrine.Talk(true);
            yield return Say(line);
            Shrine.Talk(false);
            if (pause > 0) yield return pause;
        }
    }

    /// S8. He wakes at the shrine, gives his first order, and Ysmere asks him.
    internal sealed class GoddessStage : ShrineStage
    {
        const float LongWalk = 16;
        Teacher teacher;
        GameObject line;
        MeshFilter lineMesh;
        readonly List<Vector3> drawn = new List<Vector3>();
        IHand drawer;
        bool mayDraw, ordered, pinchedBefore;
        float shownDraw = -1;

        public GoddessStage(Shared shared) : base(StageIds.Goddess, shared) { }

        protected override void Prepare()
        {
            KeepYaw();
            NeedShrine();
            S.Rig.InputLocked = false;
            Shrine.Kneel(false); Shrine.Offer(false); Shrine.RaiseStones(false);
            Shrine.SetFading(0.35f); Shrine.SetSunCover(0);
            Shrine.Settle();
            Shrine.Populate();
            Shrine.CallSoldiers();
            foreach (var child in Children()) Shrine.People.Add(child);
            // The dark is my own veil from here, so the lights of the letters shine through it until the sun is there.
            Shared.NeedVeil(S).Cover(Color.black, 1);
            S.Rig.SetDarkness(0);
            mayDraw = ordered = false; drawer = null; drawn.Clear(); shownDraw = -1;
            line = new Shape().Make("Line", Root, Look.Glow, false);
            lineMesh = line.GetComponent<MeshFilter>();
        }

        IEnumerable<Actor> Children()
        {
            Vector2 hall = new Vector2(60, 60);
            foreach (var b in Shrine.Sim.Buildings) if (b.Kind == BuildingKind.Hall) hall = new Vector2(b.Pos.X, b.Pos.Z);
            for (int i = 0; i < 4; i++)
            {
                var a = new Actor(S, Shrine.Root.transform, UnitKind.Villager, Team.Player, hall + new Vector2(-2 + i * 1.4f, 12.5f + i % 2), 0, "unit.child") { Speed = 3.4f };
                // They run round and round on the grass before the Hall.
                var way = new List<Vector2>();
                for (int k = 0; k < 160; k++) { float w = k * 0.7f + i * 1.3f; way.Add(hall + new Vector2(Mathf.Cos(w) * 4.5f, 14 + Mathf.Sin(w) * (2.2f + i * 0.4f))); }
                a.Walk(way);
                yield return a;
            }
        }

        protected override IEnumerator Script()
        {
            yield return 0.8f;
            Beside(Over(5f, k => Shared.Veil.Cover(Color.black, 1 - Look.Smooth(k))));
            yield return 2f;
            Beside(Over(6f, k => { if (Shared.Stars != null) foreach (var p in Shared.Stars.All) p.Power = 1 - k; }));
            yield return 2.2f;
            yield return She("g.wake", 0);
            Shrine.Gaze(() => Shrine.Centre + Look.Yaw(150) * 40);          // she looks down to the village with him
            yield return 3.5f;
            Shared.DropStars();
            Shrine.Gaze(() => Eyes);

            yield return She("g.level", 0.3f);
            yield return FirstOrder();

            Shrine.Gaze(() => Shrine.Centre + new Vector3(-20, 25, 300));
            Shrine.SetSunCover(1); Shrine.SetFading(0.6f);
            yield return 1.4f;
            yield return She("g.fading", 0.6f);
            Shrine.Gaze(() => Shrine.Centre + Look.Yaw(150) * 40);          // down to the village
            yield return 0.8f;
            yield return She("g.dying", 0.9f);
            // One sentence of the owner: the gods, and those who failed. The light falls on their banners.
            Shrine.Gaze(() => Eyes);
            Beside(BannersInLight());
            yield return She("g.gods", 0.4f);
            yield return She("g.failed", 0);
            yield return 1.5f;
            yield return She("g.chosen", 0.6f);

            Shrine.SetSunCover(0);
            Shrine.Kneel(true);
            yield return 3.2f;
            S.Audio.SetLoop("amb.valley", true, 0.15f);
            yield return She("goddess.owner", 2.2f);
            S.Audio.SetLoop("amb.valley", true, 0.45f);
        }

        IEnumerator BannersInLight()
        {
            yield return Over(1.4f, k => LightBanners(0.4f * k));
            yield return 7f;
            yield return Over(1.4f, k => LightBanners(0.4f * (1 - k)));
        }

        void LightBanners(float glow) { foreach (var b in Shrine.Banners) ShaderNames.SetLook(b, glow, 0, Color.white); }

        IEnumerator FirstOrder()
        {
            foreach (var a in Shrine.Soldiers) a.LookAt(Eyes);
            S.Audio.Play("unit.hello", Shrine.Soldiers[0].World, 0.8f);
            teacher = new Teacher(S, Root);
            teacher.Show(true);
            mayDraw = true;
            yield return WaitFor(() => ordered);
            if (!ordered)
            {
                // Nobody gets stuck: the line of the ghost hand becomes the order.
                drawn.Clear();
                for (int i = 0; i <= 10; i++) drawn.Add(OnGround(Vector2.Lerp(GhostFrom, GhostTo, i / 10f)));
            }
            mayDraw = false;
            teacher.Kill(); teacher = null;
            ShowLine(drawn, 1);
            Vector2 first = ShrineSet.At(142, 10.5f);
            for (int i = 0; i < Shrine.Soldiers.Count; i++)
            {
                Actor a = Shrine.Soldiers[i];
                var way = new List<Vector2>();
                for (int k = 0; k < drawn.Count; k++)
                {
                    Vector3 along = Look.Flat(drawn[Mathf.Min(k + 1, drawn.Count - 1)] - drawn[Mathf.Max(0, k - 1)]);
                    var p = new Vector2(drawn[k].x, drawn[k].z);
                    if (k == 0 && (p - first).magnitude < 2) continue;
                    way.Add(p + new Vector2(along.z, -along.x) * ((i % 3 - 1) * 1.6f) - new Vector2(along.x, along.z) * (i / 3 * 1.7f));
                }
                a.Speed = 3.3f;
                a.Walk(way);
            }
            S.Audio.Play("unit.job", Shrine.Soldiers[1].World, 0.8f);
            float until = Age + LongWalk;
            yield return (System.Func<bool>)(() => Age > until || !Shrine.Soldiers.Exists(a => a.Walking));
            foreach (var a in Shrine.Soldiers) { a.Stop(); a.LookAt(Eyes); }
            Beside(Over(1.2f, k => Fade(1 - k)));
            yield return 0.8f;
            // They salute: the blade goes up once and stays there.
            S.Audio.Play("unit.hello", Shrine.Soldiers[0].World, 1);
            foreach (var a in Shrine.Soldiers) { a.Do = Activity.Attack; a.Holds = true; }
            yield return Over(0.35f, k => { foreach (var a in Shrine.Soldiers) a.Phase = 0.34f * Look.Smooth(k); });
            yield return 1.7f;
            yield return Over(0.4f, k => { foreach (var a in Shrine.Soldiers) a.Phase = 0.34f * (1 - Look.Smooth(k)); });
            foreach (var a in Shrine.Soldiers) { a.Do = Activity.Idle; a.Holds = false; }
            yield return 0.5f;
        }

        static readonly Vector2 GhostFrom = ShrineSet.At(142, 10f), GhostTo = ShrineSet.At(112, 13f);
        Vector3 OnGround(Vector2 p) => S.World.ToWorld(new V2(p.x, p.y)) + Vector3.up * 0.06f;

        void Fade(float a) => ShowLine(drawn, a);

        void ShowLine(List<Vector3> way, float power)
        {
            Look.Kill(lineMesh.sharedMesh);
            Color c = Look.Gold.linear; c.a = power;
            lineMesh.sharedMesh = way.Count < 2 || power <= 0.01f ? null : new Shape().Ribbon(way, 0.42f, c).Build("Line");
        }

        protected override void Frame()
        {
            if (!mayDraw) return;
            IHand[] hands = { S.Hands.Left, S.Hands.Right };
            if (drawer == null)
            {
                bool any = false;
                foreach (IHand h in hands)
                {
                    if (!h.Tracked || !h.PinchHeld) continue;
                    any = true;
                    if (pinchedBefore || !S.World.RayToGround(h.Aim, out Vector3 p) || !Allowed(p)) continue;
                    drawer = h; drawn.Clear(); drawn.Add(p + Vector3.up * 0.06f);
                    h.Pulse(0.3f, 0.03f);
                    S.Audio.Play("ui.path", p, 0.6f);
                    teacher.Show(false);
                }
                pinchedBefore = any;
                if (drawer == null)
                {
                    teacher.DrawLine(OnGround(GhostFrom), OnGround(GhostTo), Dt);
                    ShowGhostLine();
                }
                return;
            }
            if (S.World.RayToGround(drawer.Aim, out Vector3 q) && Allowed(q) && drawer.PinchHeld)
            {
                q += Vector3.up * 0.06f;
                // Long steps are filled, so a fast hand also gives a line that lies on the ground.
                while (drawn.Count < 90 && Vector3.Distance(drawn[drawn.Count - 1], q) > 0.5f)
                {
                    Vector3 last = drawn[drawn.Count - 1], next = Vector3.MoveTowards(last, q, 0.5f);
                    drawn.Add(OnGround(new Vector2(next.x, next.z)));
                    if (Vector3.Distance(drawn[drawn.Count - 1], last) < 0.2f) break;
                }
                ShowLine(drawn, 1);
                return;
            }
            if (drawer.PinchHeld) return;
            drawer = null; pinchedBefore = false;
            if (drawn.Count >= 5) { ordered = true; return; }
            drawn.Clear(); ShowLine(drawn, 0);
            teacher.Show(true);
        }

        bool Allowed(Vector3 p)
        {
            float d = new Vector2(p.x - Shrine.Centre.x, p.z - Shrine.Centre.z).magnitude;
            return d > 4.6f && d < 45 && Shrine.Sim.Map.Walkable(S.World.ToSim(p));
        }

        void ShowGhostLine()
        {
            float now = teacher.Drawing;
            if (Mathf.Abs(now - shownDraw) < 0.02f) return;
            shownDraw = now;
            var way = new List<Vector3>();
            if (now > 0) for (int i = 0; i <= 12; i++) way.Add(OnGround(Vector2.Lerp(GhostFrom, GhostTo, now * i / 12)));
            ShowLine(way, 0.45f);
        }

        protected override void Leave()
        {
            teacher?.Kill(); teacher = null;
            if (lineMesh != null) Look.Kill(lineMesh.sharedMesh);
            Shared.DropStars();
            Shared.Clear(S);
            LightBanners(0);
            Shrine.SetSunCover(0); Shrine.SetFading(0.6f);
            foreach (var a in Shrine.Soldiers) { a.Stop(); a.Do = Activity.Idle; a.Holds = false; }
        }
    }
}
