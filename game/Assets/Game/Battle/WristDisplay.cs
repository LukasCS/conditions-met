// The hand is the display (DESIGN.md 5.3): three cooldown rings on the back of the hands, food, wood, gold and people on the inside
// of the off-hand wrist, the level in the wrist ring, the lives as small marks, and the hero's heart that beats with the Hall.
using CM.Contracts;
using CM.Core;
using TMPro;
using UnityEngine;

namespace CM.Battle
{
    internal sealed class WristDisplay
    {
        const float Letters = 0.0088f, Small = 0.0068f, GoalRow = 0.0125f, Touch = 0.02f, Free = 0.04f;

        readonly Field field; readonly Powers powers; readonly Heart heart;
        readonly Transform panel;
        readonly Label food, wood, gold, people, level, lives, mark, stone;
        const int MostGoals = 3;
        readonly Label[] goals = new Label[MostGoals]; readonly bool[] goalDone = new bool[MostGoals];
        readonly MissionBoard board; int goalsNow, goalsSeen = -1; bool stones;
        readonly Item healItem = new Item();
        readonly int[] shown = { -1, -1, -1, -1, -1, -1, -1 }; int stoneShown = -1;
        readonly float[] jump = new float[4];
        float open; bool touching;
        readonly float[] flash = new float[3]; readonly bool[] was = new bool[3];

        public WristDisplay(Field field, Powers powers, Heart heart, MissionBoard board)
        {
            this.field = field; this.powers = powers; this.heart = heart; this.board = board;
            panel = new GameObject("Wrist").transform; panel.SetParent(field.AtRig, false);
            food = Row(0, 0, Paint.Of(ResourceKind.Food)); wood = Row(0, 1, Paint.Of(ResourceKind.Wood)); gold = Row(0, 2, Paint.Of(ResourceKind.Gold));
            people = Row(1, 0, Paint.White); level = Row(1, 1, Paint.Gold); lives = Row(1, 2, Paint.Cold);
            stone = Row(0, 3, Paint.Of(ResourceKind.Stone)); stone.Show(false);
            for (int i = 0; i < MostGoals; i++) { goals[i] = new Label(panel, Small, Paint.Warm, TextAlignmentOptions.Left); goals[i].Show(false); }
            mark = new Label(panel, Letters * 0.8f, Paint.Heal);
            healItem.Pinched = _ => Choose();
            field.Items.Add(healItem);
            panel.gameObject.SetActive(false);
        }

        Label Row(int column, int row, Color32 color)
        {
            var l = new Label(panel, Letters, color, TextAlignmentOptions.Left);
            l.T.localPosition = new Vector3(column == 0 ? -0.086f : -0.004f, 0.0215f - row * 0.0172f, -0.001f);
            return l;
        }

        void Choose()
        {
            if (!field.Sim.Player.PowerUnlocked[(int)PowerKind.Heal]) { field.Refuse(field.Main, Facts.Say(RefuseReason.Locked)); return; }
            powers.HealChosen = !powers.HealChosen;
            field.S.Audio.Play("ui.pick", panel.position, 0.7f);
            field.Hand(field.Main).Pulse(0.4f, 0.05f);
        }

        public bool Open => open > 0.5f;
        public string Shown => food.Text + " / " + wood.Text + " / " + gold.Text + " / " + people.Text + " / " + level.Text + " / " + lives.Text;

        public string GoalsShown { get { string t = ""; for (int i = 0; i < goalsNow; i++) t += (i == 0 ? "" : " | ") + goals[i].Text; return t; } }

        /// Stone only where there is any, and what has to be done under the numbers. Texts are made only when something has changed.
        void Below(TeamState p)
        {
            bool any = p.Stone > 0 || p.Age >= 3 || field.Sim.Mission.Stone > 0;
            if (any != stones) { stones = any; stone.Show(any); goalsSeen = -1; }
            if (any && stoneShown != p.Stone) { stoneShown = p.Stone; stone.Set("Stone  " + p.Stone); }
            int sum = 17;
            var states = field.Sim.Goals;
            for (int i = 0; i < states.Count; i++) sum = sum * 31 + states[i].Have * 8 + (states[i].Done ? 1 : 0) + (states[i].Shown ? 2 : 0) + (states[i].Failed ? 4 : 0);
            if (sum == goalsSeen) return;
            goalsSeen = sum; goalsNow = 0;
            for (int turn = 0; turn < 2; turn++)            // first what is still to do, then what is done
                for (int i = 0; i < states.Count && goalsNow < MostGoals; i++)
                {
                    if (states[i].Done != (turn == 1) || states[i].Failed) continue;
                    string text = board.GoalLine(i);
                    if (text == "") continue;
                    Label l = goals[goalsNow]; goalDone[goalsNow++] = states[i].Done;
                    l.Set(text); l.SetHeight(Small); l.Tint(states[i].Done ? Paint.Heal : field.Sim.Mission.Goals[i].Optional ? Paint.Soft : Paint.Warm);
                    float wide = l.HalfWidth * 2;
                    if (wide > 0.160f) l.SetHeight(Small * 0.160f / wide);
                }
            float top = 0.0215f - (stones ? 3 : 2) * 0.0172f - 0.0165f;
            for (int i = 0; i < MostGoals; i++) { goals[i].Show(i < goalsNow); goals[i].T.localPosition = new Vector3(-0.076f, top - i * GoalRow, -0.001f); }
        }
        float Low => 0.032f + (stones ? 0.0172f : 0) + (goalsNow > 0 ? goalsNow * GoalRow + 0.002f : 0);

        void Number(Label l, int slot, int value, string word)
        {
            if (shown[slot] == value) return;
            if (slot < 3 && shown[slot] >= 0 && value > shown[slot]) jump[slot] = 1;
            shown[slot] = value;
            l.Set(word + value);
        }

        public void Tick(float dt)
        {
            TeamState p = field.Sim.Player;
            Number(food, 0, p.Food, "Food  "); Number(wood, 1, p.Wood, "Wood  "); Number(gold, 2, p.Gold, "Gold  ");
            int both = p.Population * 1000 + p.PopulationCap;
            if (shown[3] != both) { shown[3] = both; people.Set("People  " + p.Population + (p.PopulationCap > 0 ? " / " + p.PopulationCap : "")); }
            int xp = p.HeroLevel * 100000 + p.HeroXp;
            if (shown[4] != xp) { shown[4] = xp; level.Set("Level  " + p.HeroLevel); }
            Number(lives, 5, field.Sim.Setup.Life, "Life  ");
            Below(p);
            people.Tint(p.PopulationCap > 0 && p.Population >= p.PopulationCap ? Paint.Fire : Paint.White);
            for (int i = 0; i < 3; i++)
            {
                jump[i] = Mathf.Max(0, jump[i] - dt * 3);
                Label l = i == 0 ? food : i == 1 ? wood : gold;
                l.SetHeight(Letters * (1 + 0.25f * jump[i]));
            }

            IHand off = field.Hand(field.Off);
            Place(off, dt);
            for (int k = 0; k < 3; k++)
            {
                bool can = p.PowerUnlocked[k] && p.CooldownLeft[k] <= 0;
                if (can && !was[k]) flash[k] = 1;
                was[k] = can;
                flash[k] = Mathf.Max(0, flash[k] - dt * 1.5f);
            }
            if (off.Source != HandSourceKind.Script && off.Source != HandSourceKind.Mouse) { BackOfHand(field.S.Hands.Left); BackOfHand(field.S.Hands.Right); }
            else if (open > 0.5f) FlatRings();
        }

        // ---- inside of the wrist ----

        void Place(IHand off, float dt)
        {
            bool flat = off.Source == HandSourceKind.Script || !off.Tracked && field.S.Rig.IsFlat, want;
            float scale = field.Scale;
            Transform head = field.S.Rig.Head;
            if (flat)
            {
                want = true;       // a hand of a script has no wrist: the panel lies in the lower left corner of the picture
                Camera cam = field.S.Rig.Camera;
                float half = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 0.5f;
                panel.position = head.position + (head.forward * 0.5f + head.up * (-half + 0.018f + Low) + head.right * (-half * cam.aspect + 0.12f)) * scale;
                panel.rotation = head.rotation;
            }
            else
            {
                Pose wrist = off.Joint(HandJoint.Wrist);
                Vector3 fingers = wrist.rotation * Vector3.forward, back = wrist.rotation * Vector3.up, side = wrist.rotation * Vector3.right;
                Vector3 thumb = off.Side == Side.Left ? side : -side;
                panel.position = wrist.position + (-fingers * 0.062f - back * 0.036f) * scale;
                Vector3 up = thumb;
                panel.rotation = Quaternion.LookRotation(back, up);
                float turned = Vector3.Dot(-back, (field.Eyes - panel.position).normalized);
                want = off.Tracked && turned > (open > 0 ? 0.35f : 0.5f) && !(field.Gestures != null && field.Gestures.BuildPalmOpen) && field.S.Rig.Level != ViewLevel.Human;
            }
            open = Mathf.MoveTowards(open, want ? 1 : 0, dt * 6);
            if (panel.gameObject.activeSelf != open > 0) panel.gameObject.SetActive(open > 0);
            healItem.Active = open > 0.9f;
            if (open <= 0) return;
            panel.localScale = Vector3.one * open;

            Vector3 x = panel.right * scale * open, y = panel.up * scale * open, c = panel.position + panel.forward * 0.002f * scale;
            float low = Low;
            field.Air.Plane(c + y * (0.016f - low * 0.5f), x * 0.094f, y * (0.016f + low * 0.5f), Paint.Night.With(0.86f), Mark.Solid);
            field.Air.Plane(c + y * 0.0325f, x * 0.094f, y * 0.0009f, Paint.Gold.With(0.9f), Mark.Solid);
            field.Air.Plane(c - y * (low + 0.0005f), x * 0.094f, y * 0.0009f, Paint.Gold.With(0.9f), Mark.Solid);
            for (int i = 0; i < goalsNow; i++)              // a small ring for each goal, full when it is done
            {
                Vector3 g0 = panel.TransformPoint(new Vector3(-0.0835f, goals[i].T.localPosition.y, -0.001f));
                field.Air.Plane(g0, x * 0.0032f, y * 0.0032f, (goalDone[i] ? Paint.Heal : Paint.Gold).With(0.95f), Mark.Ring, 1, goalDone[i] ? 0 : 0.7f, 0.3f);
            }

            // How far the next level is, under the line with the level.
            TeamState p = field.Sim.Player;
            float part = p.HeroLevel >= Rules.MaxLevel ? 1 : Mathf.InverseLerp(Rules.XpForLevel(p.HeroLevel), Rules.XpForLevel(p.HeroLevel + 1), p.HeroXp);
            Vector3 bar = c + x * 0.028f - y * 0.0058f - panel.forward * 0.001f * scale;
            field.Air.Plane(bar, x * 0.030f, y * 0.0011f, Paint.Gold.With(0.25f), Mark.Solid);
            field.Air.Plane(bar - x * 0.030f * (1 - part), x * 0.030f * part, y * 0.0011f, Paint.Gold.With(1), Mark.Solid);
            // One small mark for each life, as cuts in wood.
            int n = Mathf.Min(field.Sim.Setup.Life, 11);
            for (int i = 0; i < n; i++)
                field.Air.Plane(c + x * (0.054f + i * 0.0032f) - y * 0.0172f - panel.forward * 0.001f * scale, x * 0.0006f, y * 0.0040f, Paint.Cold.With(0.95f), Mark.Solid);

            // The hero's heart.
            float beat = heart.Beat;
            Vector3 h = c - x * 0.109f;
            field.Air.Plane(h, x * (0.013f + 0.004f * beat), y * (0.013f + 0.004f * beat), Paint.Red.With(0.35f + 0.65f * beat), Mark.Spot, 0, 0, 0.9f);
            field.Air.Plane(h, x * 0.0105f, y * 0.0105f, Paint.Red.With(0.85f), Mark.Ring, heart.HallPart, 0.78f, 0.5f);

            // The green mark: touch it, then hold a still palm over the wounded.
            Vector3 g = c + x * 0.110f;
            bool can = p.PowerUnlocked[1] && p.CooldownLeft[1] <= 0;
            healItem.At = g; healItem.Radius = 0.014f * scale;
            float grow = powers.HealChosen ? 1.15f + 0.1f * Mathf.Sin(field.Clock * 8) : healItem.Hovered ? 1.12f : 1;
            field.Air.Plane(g, x * 0.0115f * grow, y * 0.0115f * grow, (can ? Paint.Heal : Paint.Grey).With(powers.HealChosen ? 1 : 0.55f), Mark.Spot, 0, 0, 0.6f);
            Vector3 front = g - panel.forward * 0.001f * scale;
            field.Air.Plane(front, x * 0.0062f, y * 0.0018f, (can ? Paint.Heal : Paint.Grey), Mark.Solid);
            field.Air.Plane(front, x * 0.0018f, y * 0.0062f, (can ? Paint.Heal : Paint.Grey), Mark.Solid);
            mark.Show(powers.HealChosen);
            if (powers.HealChosen) { mark.Set("Hold a palm over them"); mark.T.localPosition = new Vector3(0, 0.043f, 0); }

            // Touch with the index finger of the other hand.
            IHand main = field.Hand(field.Main);
            if (!main.Tracked || main.Source != HandSourceKind.TrackedHand) return;
            float d = Vector3.Distance(main.Joint(HandJoint.IndexTip).position, g) / scale;
            if (!touching && d < Touch) { touching = true; Choose(); } else if (touching && d > Free) touching = false;
        }

        // ---- back of the hand ----

        void BackOfHand(IHand hand)
        {
            if (!hand.Tracked) return;
            Pose palm = hand.Palm;
            float scale = field.Scale;
            Vector3 back = palm.rotation * Vector3.up, x = palm.rotation * Vector3.right * scale, y = palm.rotation * Vector3.forward * scale;
            if (Vector3.Dot(back, field.Eyes - palm.position) < 0) return;            // the rings lie on the back only
            Vector3 c = palm.position + back * 0.026f * scale;
            for (int k = 0; k < 3; k++) Ring(k, c + x * ((k - 1) * 0.0235f + (hand.Side == Side.Left ? 0.009f : -0.009f)) + y * (k == 1 ? 0.006f : 0), x, y, 0.0106f);

            Pose wrist = hand.Joint(HandJoint.Wrist);
            Vector3 wx = wrist.rotation * Vector3.right * scale, wy = wrist.rotation * Vector3.up * scale;
            field.Air.Plane(wrist.position - wrist.rotation * Vector3.forward * 0.02f * scale, wx * 0.041f, wy * 0.034f, Paint.Red.With(0.25f + 0.6f * heart.Beat), Mark.Ring, 1, 0.93f, 0.8f);
        }

        void Ring(int power, Vector3 at, Vector3 x, Vector3 y, float r)
        {
            TeamState p = field.Sim.Player;
            Color32 color = Paint.Of((PowerKind)power);
            if (!p.PowerUnlocked[power]) { field.Air.Plane(at, x * r, y * r, Paint.Grey.With(0.35f), Mark.Ring, 1, 0.88f); return; }
            float full = Mathf.Max(0.01f, p.CooldownFull[power]), part = 1 - Mathf.Clamp01(p.CooldownLeft[power] / full);
            float size = r * (1 + 0.5f * flash[power]);
            field.Air.Plane(at, x * size, y * size, color.With(0.95f), Mark.Ring, part, 0.7f, part >= 1 ? 0.7f : 0.2f);
            if (part >= 1) field.Air.Plane(at, x * size * 0.85f, y * size * 0.85f, color.With(0.5f + 0.5f * flash[power]), Mark.Spot, 0, 0, 0.9f);
        }

        /// Mouse and script do not show the back of a hand: the same rings next to the numbers.
        void FlatRings()
        {
            float scale = field.Scale;
            Vector3 x = panel.right * scale, y = panel.up * scale, c = panel.position + y * 0.052f - x * 0.072f;
            for (int k = 0; k < 3; k++) Ring(k, c + x * (k * 0.032f), x, y, 0.0125f);
        }
    }

    /// In Everbanner his heart is in the Hall of the village (DESIGN.md 8.1): a red light in the hearth, the same beat at the wrist,
    /// and the heartbeat of the bedroom when the Hall is hurt.
    internal sealed class Heart
    {
        readonly Field field;
        float phase, hurt, lastHp = -1;

        public Heart(Field field) { this.field = field; }
        public float Beat { get; private set; }
        public float HallPart { get; private set; } = 1;
        public bool Hurt => hurt > 0;

        public void Clear() { hurt = 0; lastHp = -1; phase = 0; }

        public void Tick(float dt)
        {
            BuildingView hall = field.Buildings.FindRole(BuildingRole.Hall, Team.Player);
            if (hall == null && (field.Sim.Mission.HasHall || field.Sim.Result == MatchResult.Lost)) { Beat = 0; HallPart = 0; return; }
            if (hall == null) { HallPart = 1; phase = Mathf.Repeat(phase + dt * 0.95f, 1); Beat = Stroke(phase); return; }       // on the way without a village: it beats calmly
            if (lastHp >= 0 && hall.Hp < lastHp - 0.01f) hurt = 6;
            lastHp = hall.Hp; hurt -= dt;
            HallPart = hall.MaxHp > 0 ? hall.Hp / hall.MaxHp : 1;
            float perSecond = hurt > 0 ? Mathf.Lerp(2.3f, 1.35f, HallPart) : Mathf.Lerp(1.5f, 0.95f, HallPart);
            float before = phase;
            phase = Mathf.Repeat(phase + dt * perSecond, 1);
            Beat = Stroke(phase);
            if (phase < before && hurt > 0) field.S.Audio.Play("room.heart", field.Eyes, Mathf.Lerp(1f, 0.45f, HallPart));

            if (field.S.Rig.Level == ViewLevel.Sky) return;
            Vector3 door = hall.At + Quaternion.Euler(0, hall.Turns * 90, 0) * new Vector3(0, 1.5f + hall.Lift, -hall.Size * 0.5f - 0.25f);
            Transform head = field.S.Rig.Head;
            field.Air.Plane(door, head.right * (1.7f + Beat), head.up * (1.7f + Beat), Paint.Red.With(0.22f + 0.55f * Beat), Mark.Spot, 0, 0, 1);
            field.Marks.OnGround(new V2(door.x, door.z), 3.4f, Paint.Red.With(0.10f + 0.3f * Beat), Mark.Spot, 0, 0, 0.9f);
        }

        /// Two strokes, as a heart does.
        static float Stroke(float phase) => Mathf.Max(Mathf.Exp(-phase * 11), phase > 0.24f ? 0.65f * Mathf.Exp(-(phase - 0.24f) * 11) : 0);
    }
}
