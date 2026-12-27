// The six first steps, each finished by doing it once (DESIGN.md 9). A see-through hand shows the gesture at the real thing.
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class Tutorial
    {
        public const int Steps = 6;
        const float Round = 3.4f, PullDistance = 0.25f, After = 1.1f;      // s, real m, s

        readonly Field field; readonly HandWork left, right; readonly BuildPalm palm; readonly Powers powers;
        readonly Label title, hint, count;
        GhostHand ghostMain, ghostOff;
        readonly GameObject[] straw = new GameObject[3];
        readonly V2[] strawAt = new V2[3];
        readonly Vector3[] strawSpeed = new Vector3[3]; readonly float[] strawAge = new float[3];
        int standing;
        float clock, celebrate; Vector3 rigLast; float pulled; ViewLevel levelLast;
        int lifts, drops, ways, sweeps, throws; bool housePlaced;
        Vector3 boardAt; bool boardSet;

        public int Step { get; private set; }         // 0..5, 6 = done
        public bool Done => Step >= Steps;
        public bool Running { get; private set; }
        public int StrawStanding => standing;
        public string Title => title.Text;

        public Tutorial(Field field, HandWork left, HandWork right, BuildPalm palm, Powers powers)
        {
            this.field = field; this.left = left; this.right = right; this.palm = palm; this.powers = powers;
            title = new Label(field.AtRig, 0.03f, Paint.White); hint = new Label(field.AtRig, 0.019f, Paint.Warm); count = new Label(field.AtRig, 0.014f, Paint.Soft);
            ShowText(false);
        }

        void ShowText(bool on) { title.Show(on); hint.Show(on); count.Show(on); }

        /// call: the villagers come to the front. Not when he goes on from a save, they may be at work.
        public void Begin(V2 hall, bool call = true)
        {
            Running = true; Step = 0; clock = 0;
            ghostMain = new GhostHand(field.Main, field.AtRig, field.S.Art);
            ghostOff = new GhostHand(field.Off, field.AtRig, field.S.Art);
            PlaceStraw(hall);
            if (call) CallVillagers(hall);
            Remember();
            boardSet = false;
        }

        /// The villagers wait behind the Hall. They come to the front, so the player sees them all.
        void CallVillagers(V2 hall)
        {
            var ids = new System.Collections.Generic.List<int>();
            foreach (UnitView v in field.Units.All) if (v.Alive && v.Team == Team.Player && Facts.Worker(v.Kind)) ids.Add(v.Id);
            if (ids.Count > 0) field.Order(new Command { Type = CommandType.Move, Units = ids.ToArray(), Point = new V2(hall.X + 10, hall.Z - 11) }, field.LastSide);
        }

        /// Three figures of straw on free, dry ground next to the village.
        void PlaceStraw(V2 hall)
        {
            V2 middle = new V2(hall.X + 26, hall.Z + 4);
            for (int ring = 0; ring < 12; ring++)
            {
                float a = ring * 0.6f;
                var p = new V2(hall.X + Mathf.Cos(a) * (24 + ring), hall.Z + Mathf.Sin(a) * (24 + ring) * 0.6f + 2);
                bool free = true;
                for (int i = -1; i <= 1; i++) free &= Free(new V2(p.X + 1, p.Z + i * 3.4f));
                if (!free) continue;
                middle = p; break;
            }
            for (int i = 0; i < 3; i++)
            {
                strawAt[i] = new V2(middle.X + (i == 1 ? 1.6f : 0), middle.Z + (i - 1) * 3.4f);
                straw[i] = field.S.Art.Create("prop.straw", field.Root);
                straw[i].transform.position = field.S.World.ToWorld(strawAt[i]);
                straw[i].transform.rotation = Quaternion.Euler(0, 180 + (i - 1) * 18, 0);
                strawAge[i] = -1;
            }
            standing = 3;
        }

        bool Free(V2 p)
        {
            if (!field.Sim.Map.Walkable(p) || field.Buildings.At(p, 1.5f) != null) return false;
            for (int i = 0; i < field.Sim.Nodes.Count; i++) if (field.Sim.Nodes[i].Amount > 0 && (field.Sim.Nodes[i].Pos - p).Length < 4) return false;
            return true;
        }

        /// Counts from the moment a step is done, not from the moment the next words appear: the player may be quicker than the words.
        void Remember()
        {
            lifts = left.Lifts + right.Lifts; drops = left.DropsOnWood + right.DropsOnWood; ways = left.Ways + right.Ways; sweeps = left.Sweeps + right.Sweeps;
            throws = powers.WindThrows; housePlaced = false;
            FromHere();
        }

        void FromHere() { rigLast = field.S.Rig.Root.position; levelLast = field.S.Rig.Level; pulled = 0; }

        public void HousePlaced() { housePlaced = true; }

        /// Wind of the hero: figures in the cone fly away, whatever the step is.
        public void Wind(V2 tip, V2 way, float length)
        {
            if (!Running) return;
            for (int i = 0; i < 3; i++)
            {
                if (straw[i] == null || strawAge[i] >= 0) continue;
                V2 d = strawAt[i] - tip; float l = d.Length;
                if (l > length + 1 || l > 0.5f && (d.X * way.X + d.Z * way.Z) / l < 0.82f) continue;
                strawAge[i] = 0; standing--;
                strawSpeed[i] = new Vector3(way.X, 0, way.Z) * 13 + Vector3.up * (6 + i);
                field.Effects.Burst(straw[i].transform.position + Vector3.up, Paint.Straw, 16, 5, 0.12f, 1.2f, 5, 0, Mark.Solid);
            }
        }

        bool Finished()
        {
            switch (Step)
            {
                case 0: return left.Lifts + right.Lifts > lifts;
                case 1: return left.DropsOnWood + right.DropsOnWood > drops;
                case 2:
                    Vector3 now = field.S.Rig.Root.position;
                    if (field.S.Rig.Level == levelLast) { Vector3 d = now - rigLast; d.y = 0; if (d.magnitude < 0.5f * field.Scale) pulled += d.magnitude / field.Scale; }
                    rigLast = now; levelLast = field.S.Rig.Level;
                    return pulled > PullDistance;
                case 3: return housePlaced;
                case 4: return left.Ways + right.Ways > ways;
                case 5: return standing == 0 || standing < 3 && powers.WindThrows > throws + 1 || powers.WindThrows > throws + 4;
                default: return false;
            }
        }

        public void Tick(float dt)
        {
            TickStraw(dt);
            if (!Running) return;
            clock += dt;
            if (celebrate > 0)
            {
                celebrate -= dt;
                ghostMain.Tracked = ghostOff.Tracked = false;
                if (celebrate > 0) return;
                Step++; clock = 0; boardSet = false; FromHere();
                if (Done) { End(); field.Order(new Command { Type = CommandType.TutorialDone }, field.LastSide); return; }
            }
            Board(dt);
            if (Finished())
            {
                celebrate = After; Remember();
                title.Tint(Paint.Heal); hint.Set(""); written = -1;
                field.S.Audio.Play("ui.drop", title.T.position);
                field.S.Audio.Play("work.build", title.T.position, 0.6f);
                field.Effects.Burst(title.T.position, Paint.Heal, 18, 0.35f * field.Scale, 0.01f * field.Scale, 0.9f, 0.3f * field.Scale);
                return;
            }
            Show();
        }

        /// The player knows it already: the war begins as after the last lesson.
        public void Skip()
        {
            if (!Running) return;
            End(); Step = Steps;
            field.Order(new Command { Type = CommandType.TutorialDone }, field.LastSide);
        }

        /// Ends without the rest (the first raiders come, or a return to an anchor).
        public void Stop() { if (Running) End(); }

        void End()
        {
            Running = false; ShowText(false);
            ghostMain?.Remove(); ghostOff?.Remove(); ghostMain = ghostOff = null;
        }

        public void Clear() { Stop(); for (int i = 0; i < 3; i++) { if (straw[i] != null) Things.Remove(straw[i]); straw[i] = null; } }

        void TickStraw(float dt)
        {
            for (int i = 0; i < 3; i++)
            {
                if (straw[i] == null) continue;
                if (strawAge[i] < 0)
                {
                    if (Step == 5 && Running) field.Marks.OnGround(strawAt[i], 1.5f, Paint.Wind.With(0.6f + 0.3f * Mathf.Sin(field.Clock * 4)), Mark.Ring, 1, 0.86f, 0.5f);
                    continue;
                }
                strawAge[i] += dt;
                strawSpeed[i].y -= 13 * dt;
                Transform t = straw[i].transform;
                t.position += strawSpeed[i] * dt;
                t.Rotate(new Vector3(300, 170, 60) * dt);
                if (strawAge[i] > 0.4f && t.position.y < field.S.World.ToWorld(field.S.World.ToSim(t.position)).y)
                {
                    field.Effects.Dust(t.position, 1, 8, Paint.Straw);
                    Things.Remove(straw[i]); straw[i] = null;
                }
            }
        }

        // ---- text ----

        static readonly string[] Titles = { "Lift a villager", "Put her down at a tree", "Pull the land", "Build a house", "Lead the soldiers", "Throw wind" };

        static string How(int step, HandSourceKind source, bool leftIsOff)
        {
            string off = leftIsOff ? "left" : "right";
            bool mouse = source == HandSourceKind.Mouse || source == HandSourceKind.Script, controller = source == HandSourceKind.Controller;
            switch (step)
            {
                case 0: return mouse ? "Hold the left button on her" : controller ? "Point at her and hold the trigger" : "Pinch her with two fingers";
                case 1: return mouse ? "Let go of the button over a tree" : controller ? "Let go of the trigger over a tree" : "Open your fingers over a tree";
                case 2: return mouse ? "W A S D, or drag with the middle button" : controller ? "Hold grip and pull" : "Make a fist over the ground and pull";
                case 3: return mouse ? "Hold Tab, take the house, put it on the grass" : controller ? "Hold X or A of your " + off + " hand, take the house,\nput it on the grass" : "Turn your " + off + " palm up, take the house,\nput it on the grass";
                case 4: return mouse ? "Hold Shift and drag over them. Then draw a way with the left button" : controller ? "Hold grip and trigger and sweep over them.\nThen draw a way with the trigger" : "Sweep a flat palm over them.\nThen pinch the ground and draw a way";
                default: return mouse ? "Hold the right button on the straw figures, drag, let go" : controller ? "Hold B or Y and swing at the straw figures" : "Open your palm and push it at the straw figures";
            }
        }

        Vector3 Goal()
        {
            switch (Step)
            {
                case 0: case 1:
                    UnitView held = left.Held ?? right.Held;
                    if (Step == 1 && held != null) { NodeState tree = Tree(field.S.World.ToSim(held.Now)); if (tree != null) return field.S.World.ToWorld(tree.Pos); }
                    UnitView v = Villager(); return v != null ? v.Shown : Middle();
                case 3: return field.S.World.ToWorld(HousePlace());
                case 4: UnitView s = Soldier(); return s != null ? s.Shown : Middle();
                case 5: return field.S.World.ToWorld(strawAt[1]);
                default: return Middle();
            }
        }

        Vector3 Middle()
        {
            Vector3 f = field.S.Rig.Head.forward; f.y = 0; f = f.sqrMagnitude < 0.01f ? Vector3.forward : f.normalized;
            V2 p = field.S.World.ToSim(field.Eyes + f * field.Scale * 1.1f);
            return field.S.World.ToWorld(p);
        }

        /// The board stands 1.3 m away beside the thing it speaks about, and moves only when the player has turned away from it.
        int written = -1;
        void Board(float dt)
        {
            Transform rig = field.AtRig;
            Vector3 eyes = rig.InverseTransformPoint(field.Eyes), goal = rig.InverseTransformPoint(Goal()) - eyes;
            goal.y = 0;
            if (goal.sqrMagnitude < 0.01f) goal = Vector3.forward;
            Vector3 want = eyes + goal.normalized * 1.3f + Vector3.down * 0.42f;
            Vector3 look = rig.InverseTransformDirection(field.S.Rig.Head.forward); look.y = 0;
            if (!boardSet) { boardSet = true; boardAt = want; ShowText(true); title.Tint(Paint.White); }
            else if (Vector3.Angle(boardAt - eyes, want - eyes) > 28 || (boardAt - eyes).magnitude > 1.9f) boardAt = Vector3.Lerp(boardAt, want, 1 - Mathf.Exp(-dt * 3));
            int now = Step * 100 + (int)field.Hand(field.Main).Source * 10 + (int)field.Off;
            if (now != written)
            {
                written = now;
                title.Set(Titles[Step]);
                hint.Set(How(Step, field.Hand(field.Main).Source, field.Off == Side.Left));
                count.Set(Step + 1 + " / " + Steps);
            }
            Quaternion face = Quaternion.Inverse(rig.rotation) * Label.Facing(rig.TransformPoint(boardAt), field.Eyes);
            title.T.localPosition = boardAt; hint.T.localPosition = boardAt + face * Vector3.down * 0.062f; count.T.localPosition = boardAt + face * Vector3.up * 0.042f;
            title.T.localRotation = hint.T.localRotation = count.T.localRotation = face;
            float a = Mathf.Clamp01(clock * 2);
            title.Fade(a); hint.Fade(a); count.Fade(a);
            // A dark plate behind the words, or they get lost before the trees.
            bool two = hint.Text.IndexOf('\n') >= 0;
            float wide = Mathf.Max(title.HalfWidth, hint.HalfWidth) + 0.035f, low = two ? 0.115f : 0.09f, high = 0.068f;
            Vector3 x = title.T.right * field.Scale, y = title.T.up * field.Scale, back = title.T.forward * (0.012f * field.Scale);
            Vector3 middle = title.T.position + back + y * ((high - low) * 0.5f);
            field.Air.Plane(middle, x * wide, y * ((high + low) * 0.5f), Paint.Night.With(0.62f * a), Mark.Solid);
            field.Air.Plane(middle - y * ((high + low) * 0.5f), x * wide, y * 0.0018f, Paint.Gold.With(0.9f * a), Mark.Solid);
        }

        // ---- the hands that show it ----

        /// The villager next to the player.
        UnitView Villager()
        {
            UnitView best = null; float most = float.MaxValue;
            foreach (UnitView v in field.Units.All)
            {
                if (!v.Alive || v.Team != Team.Player || !Facts.Worker(v.Kind) || v.Held) continue;
                float d = (v.Now - field.Eyes).sqrMagnitude * (v == shownVillager ? 0.8f : 1);
                if (d < most) { most = d; best = v; }
            }
            return shownVillager = best;
        }
        UnitView shownVillager;
        UnitView Soldier() { foreach (UnitView v in field.Units.All) if (v.Alive && v.Team == Team.Player && Facts.Soldier(v.Kind)) return v; return null; }

        /// A tree not far from her that the player can see without turning. It stays the same one until it is gone.
        NodeState goalTree; float treeAge;
        NodeState Tree(V2 near)
        {
            if (goalTree != null && goalTree.Amount > 0 && field.Clock - treeAge < 6) return goalTree;
            treeAge = field.Clock;
            NodeState best = null; float most = float.MaxValue;
            Vector3 eyes = field.Eyes, look = field.S.Rig.Head.forward;
            for (int i = 0; i < field.Sim.Nodes.Count; i++)
            {
                NodeState n = field.Sim.Nodes[i];
                if (n.Kind != ResourceKind.Wood || n.Amount <= 0) continue;
                float d = (n.Pos - near).Length + 2 * Mathf.Max(0, Vector3.Angle(field.S.World.ToWorld(n.Pos) - eyes, look) - 18);
                if (d < most) { most = d; best = n; }
            }
            return goalTree = best;
        }

        V2 housePlace; bool houseFound;
        V2 HousePlace()
        {
            if (houseFound) return housePlace;
            houseFound = true;
            BuildingView hall = field.Buildings.FindRole(BuildingRole.Hall, Team.Player);
            V2 h = hall != null ? hall.Pos : new V2(60, 60);
            for (int i = 0; i < 40; i++)
            {
                float a = -2.4f - i * 0.5f, r = 14 + i * 0.5f;
                V2 p = Rules.Snap(BuildingKind.House, new V2(h.X + Mathf.Cos(a) * r, h.Z + Mathf.Sin(a) * r));
                if (field.Sim.Map.CanPlace(BuildingKind.House, p, 0) && field.Buildings.At(p, 4) == null) { housePlace = p; return p; }
            }
            return housePlace = new V2(h.X, h.Z - 14);
        }

        static float Ease(float t, float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void Show()
        {
            float t = Mathf.Repeat(clock, Round) / Round, scale = field.Scale, s = scale;
            // The player already does it: the ghost steps back.
            bool busy = left.State != HandWork.Doing.Nothing || right.State != HandWork.Doing.Nothing || palm.Slow && Step != 3;
            ghostMain.Tracked = !busy; ghostOff.Tracked = false;
            if (busy && Step != 1) return;

            Vector3 look = Goal() - field.Eyes; look.y = 0; look = look.sqrMagnitude < 0.01f ? Vector3.forward : look.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, look) * (field.Main == Side.Right ? 1 : -1);
            // The wrist stays on the side of the player, as with his own hand.
            Quaternion down = Quaternion.LookRotation(Quaternion.AngleAxis(20, Vector3.Cross(Vector3.up, look)) * look, Vector3.up);
            Quaternion flat = Quaternion.LookRotation(look, Vector3.up);
            switch (Step)
            {
                case 0:
                {
                    UnitView v = Villager(); if (v == null) { ghostMain.Tracked = false; return; }
                    Vector3 top = v.Top;
                    float up = 0.16f * s * (1 - Ease(t, 0, 0.3f)) + 0.12f * s * Ease(t, 0.55f, 0.9f);
                    ghostMain.PinchAt(top + Vector3.up * up, down, Ease(t, 0.32f, 0.48f));
                    Ring(v.Shown);
                    break;
                }
                case 1:
                {
                    UnitView held = left.Held ?? right.Held;
                    UnitView v = held ?? Villager(); if (v == null) return;
                    NodeState tree = Tree(field.S.World.ToSim(v.Now)); if (tree == null) return;
                    Vector3 a = v.Now + Vector3.up * 2, b = field.S.World.ToWorld(tree.Pos) + Vector3.up * 4.5f;
                    Ring(field.S.World.ToWorld(tree.Pos));
                    ghostMain.Tracked = true;
                    float go = Ease(t, 0.1f, 0.6f);
                    if (held != null) { a = b + Vector3.up * 0.14f * s; go = Ease(t, 0, 0.4f); }
                    ghostMain.PinchAt(Vector3.Lerp(a, b, go) + Vector3.up * (0.12f * s * Mathf.Sin(go * Mathf.PI)), down, 1 - Ease(t, 0.62f, 0.75f));
                    break;
                }
                case 2:
                {
                    Vector3 p = Middle() + Vector3.up * 0.13f * s;
                    bool controller = field.Hand(field.Main).Source == HandSourceKind.Controller;
                    float pull = Ease(t, 0.3f, 0.8f);
                    ghostMain.PalmAt(p + look * (0.16f - 0.34f * pull) * s + Vector3.up * (0.05f * s * (1 - Ease(t, 0.05f, 0.25f))), flat, Ease(t, 0.12f, 0.26f) * (1 - Ease(t, 0.84f, 0.95f)), 0.4f);
                    if (controller) ghostMain.Tracked = true;
                    break;
                }
                case 3:
                {
                    Vector3 place = field.S.World.ToWorld(HousePlace());
                    field.Marks.OnGround(HousePlace(), 4.4f, Paint.Gold.With(0.55f + 0.3f * Mathf.Sin(field.Clock * 4)), Mark.Ring, 1, 0.92f, 0.5f);
                    if (palm.Carrying)
                    {
                        ghostMain.Tracked = true;
                        ghostMain.PinchAt(place + Vector3.up * (0.05f + 0.1f * (1 - Ease(t, 0, 0.4f))) * s, down, 1 - Ease(t, 0.55f, 0.7f));
                        break;
                    }
                    // The off hand turns its palm up in front of the player, the main hand takes from it.
                    ghostOff.Tracked = !palm.Open; ghostMain.Tracked = !palm.Open;
                    Vector3 tray = field.Eyes + (look * 0.62f - side * 0.13f + Vector3.down * 0.42f) * s;
                    float turn = Ease(t, 0, 0.25f) * 170;
                    ghostOff.PalmAt(tray, flat * Quaternion.Euler(0, 0, field.Off == Side.Left ? -turn : turn), 0, 0.6f);
                    Vector3 take = tray + Vector3.up * 0.06f * s;
                    ghostMain.PinchAt(Vector3.Lerp(tray + (side * 0.24f + Vector3.up * 0.12f) * s, take, Ease(t, 0.3f, 0.5f)) + (side * 0.2f + look * 0.12f + Vector3.up * 0.05f) * s * Ease(t, 0.62f, 0.9f), down, Ease(t, 0.5f, 0.6f));
                    break;
                }
                case 4:
                {
                    bool chosen = false;
                    foreach (int id in field.Selected) { UnitView v = field.Units.Find(id); if (v != null && Facts.Soldier(v.Kind)) chosen = true; }
                    UnitView one = Soldier(); if (one == null) { ghostMain.Tracked = false; return; }
                    if (!chosen)
                    {
                        foreach (UnitView v in field.Units.All) if (v.Alive && v.Team == Team.Player && Facts.Soldier(v.Kind)) Ring(v.Shown);
                        ghostMain.PalmAt(one.Shown + Vector3.up * 0.1f * s + side * Mathf.Lerp(-0.14f, 0.14f, Ease(t, 0.1f, 0.85f)) * s, flat, 0, 0.8f);
                    }
                    else
                    {
                        Vector3 a = one.Shown + side * 0.05f * s, b = a + (side * 0.32f + look * 0.1f) * s;
                        float go = Ease(t, 0.25f, 0.85f);
                        Vector3 p = Vector3.Lerp(a, b, go) + look * Mathf.Sin(go * Mathf.PI) * 0.07f * s;
                        p = field.S.World.ToWorld(field.S.World.ToSim(p));
                        V2 before = field.S.World.ToSim(a); float metres = 0;
                        for (int i = 1; i <= 10 && go > 0; i++)
                        {
                            float g = go * i / 10;
                            V2 next = field.S.World.ToSim(Vector3.Lerp(a, b, g) + look * Mathf.Sin(g * Mathf.PI) * 0.07f * s);
                            field.Marks.LineOnGround(before, next, 0.014f * s, metres, Paint.Gold.With(0.4f), 0.4f);
                            metres += (next - before).Length; before = next;
                        }
                        ghostMain.PinchAt(p + Vector3.up * 0.012f * s, down, Ease(t, 0.08f, 0.2f) * (1 - Ease(t, 0.88f, 0.97f)));
                    }
                    break;
                }
                case 5:
                {
                    Vector3 to = field.S.World.ToWorld(strawAt[1]) - field.Eyes;
                    Vector3 p = field.Eyes + (look * 0.42f + Vector3.down * 0.36f + side * 0.14f) * s;
                    float push = Ease(t, 0.42f, 0.56f) - Ease(t, 0.8f, 1f);
                    // Fingers up, palm to the front.
                    Quaternion front = Quaternion.LookRotation(Vector3.up, -look);
                    ghostMain.PalmAt(p + look * (0.26f * push - 0.05f * Ease(t, 0.2f, 0.4f) * (1 - push)) * s, front, 0, 1);
                    if (t > 0.5f && t < 0.8f && field.Effects != null && Mathf.Repeat(clock, 0.06f) < 0.017f)
                        field.Effects.Mote(p + look * 0.36f * s, Paint.Wind.With(0.7f), 0.01f * s, 0.02f * s, 0.5f);
                    break;
                }
            }
        }

        void Ring(Vector3 at) => field.Marks.OnGround(field.S.World.ToSim(at), 1.6f, Paint.Gold.With(0.6f + 0.35f * Mathf.Sin(field.Clock * 5)), Mark.Ring, 1, 0.84f, 0.6f, 0.2f);
    }
}
