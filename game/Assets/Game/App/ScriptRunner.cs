// Plays the game without a person (DESIGN.md 16): a text file with one command in each line, or a play test that calls the same methods.
//   # note                       wait 2.5                     speed 4               quit
//   touch room.photo 1           pinch a target of the story or of the battle for 1 s (waits up to 60 s until it is there)
//   click                        one click with the mouse of the computer in the bedroom
//   look 20 -10                  turns the head: degrees to the right, degrees up (at human scale)
//   line 36,110 46,118           draws a line on the ground
//   lift villager                takes the nearest one     drop tree | drop 120,60
//   select swordsmen             sweep over them           path 90,60 120,70    a drawn line for the selected ones
//   build house 90,60            takes it from the building palm and puts it there
//   wind 120,60 1,0              throws wind over a place in a direction
//   gift 3                       sets the gift, for a start with -start S12
//   go S8                        goes to a scene           play S1              does all that a player does in this scene
//   play S10 liraen | play TITLE begin | play MISSIONS liraen.2 | play BETWEEN rest     the choices in these scenes
//   mission liraen.1             begins a mission          save | leave | continue | restart     what the menu in the war does
//   win | lose                   ends the war (developer)
//   until stage S12 60           waits at most 60 s        until wood 200 60 | until units 5 60
//   expect stage S8              expect wood > 100         (also food, gold, units, life, gift)     expect mission liraen.1
//   shot name                    picture into the shots folder
// The commands for a whole war (auto, idle, follow, crowd, measure ...) stand in ScriptRunner.War.cs.
// The first command that fails writes "CM SCRIPT FAILED" and ends the program with code 4. A good end is code 0.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using CM.Player;
using CM.Story;
using UnityEngine;

namespace CM.App
{
    public sealed partial class ScriptRunner
    {
        readonly GameApp app;
        readonly ScriptHands hands;

        public ScriptRunner(GameApp app) { this.app = app; hands = (ScriptHands)app.Services.Hands; Rest(); }

        /// The first thing that did not work, or null.
        public string Error { get; private set; }

        Services S => app.Services;
        ScriptHand Right => hands.RightHand;
        Vector3 Eyes => S.Rig.Head.position;
        BattleStage Battle => app.Battle;
        ISim Sim => app.Battle.Sim;

        bool Fail(string what) { Error ??= what; return false; }

        // ---------------------------------------------------------------- hands

        /// Hands down beside the body, pointing at the floor, so that nothing is touched by chance.
        public void Rest()
        {
            foreach (ScriptHand h in new[] { hands.LeftHand, hands.RightHand })
            {
                h.SetPinch(false); h.SetGrip(false); h.Pose = PowerPose.None; h.Sweep = false; h.Heal = false; h.Finger = h.Seeds = h.Banner = null; h.PalmSpeedReal = Vector3.zero;
                Vector3 side = S.Rig.Root.right * (h.Side == Side.Left ? -0.35f : 0.35f);
                Vector3 p = Eyes + (side + Vector3.down * 0.75f + S.Rig.Root.forward * 0.1f) * S.Rig.Scale;
                h.Palm = new Pose(p, Quaternion.LookRotation(S.Rig.Root.forward + Vector3.down, Vector3.up));
                h.PinchPoint = p;
                h.Aim = new Ray(p, Vector3.down);
            }
        }

        /// Near things are touched, far things get the ray.
        void HandTo(ScriptHand h, Vector3 p)
        {
            Vector3 way = p - Eyes;
            float reach = 0.75f * S.Rig.Scale;
            Vector3 at = way.magnitude <= reach ? p : Eyes + way.normalized * (0.45f * S.Rig.Scale);
            h.Place(at, Eyes);
            // As a giant he reaches down with a level hand, not with the arm straight away from his face.
            Vector3 level = new Vector3(way.x, 0, way.z);
            if (S.Rig.Level != ViewLevel.Human && level.sqrMagnitude > 0.01f)
            {
                Quaternion turn = Quaternion.LookRotation(level.normalized + Vector3.down * 0.35f);
                h.Palm = new Pose(at - turn * HandPoses.PinchPoint(h.Side) * S.Rig.Scale, turn);
                h.PinchPoint = at;
            }
            h.Aim = new Ray(Eyes, way.normalized);
        }

        void HandTo(ScriptHand h, V2 p) => HandTo(h, S.World.ToWorld(p));

        bool Find(string id, out Vector3 p) => StoryStages.TryGetTarget(id, out p) || (app.StageId == StageIds.Battle && Battle.TryGetTarget(id, out p));

        bool Blinking => S.Rig is PlayerRig rig && rig.Blinking;

        /// Turns the head to a thing, as a person does before he touches it. Only at human scale: a giant sees the whole valley.
        IEnumerator LookAt(Vector3 p)
        {
            if (S.Rig.Level != ViewLevel.Human || !S.Rig.IsFlat) yield break;
            Transform head = S.Rig.Head;
            Quaternion from = head.rotation, to = Quaternion.LookRotation(p - head.position);
            to = Quaternion.Slerp(from, to, 0.85f);                 // eyes do the rest
            Vector3 e = to.eulerAngles;
            to = Quaternion.Euler(e.x, e.y, 0);
            for (float t = 0; t < 0.5f; t += Time.deltaTime) { head.rotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0, 1, t / 0.5f)); yield return null; }
        }

        // ---------------------------------------------------------------- story

        public IEnumerator Until(Func<bool> what, float limit, string name)
        {
            for (float t = 0; !what(); t += Time.deltaTime)
            {
                if (t > limit) { Fail($"not in {limit:0} s: {name}, scene {app.StageId}"); yield break; }
                yield return null;
            }
        }

        public IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }

        public IEnumerator Touch(string id, float hold = 0.2f, float wait = 60)
        {
            Vector3 p = default;
            yield return Until(() => Find(id, out p) && !Blinking, wait, id);
            if (Error != null) yield break;
            yield return LookAt(p);
            Find(id, out p);
            HandTo(Right, p);
            yield return null; yield return null;
            Right.SetPinch(true);
            for (float t = 0; t < hold; t += Time.deltaTime) yield return null;
            yield return null; yield return null;
            Right.SetPinch(false);
            yield return null; yield return null;
            Rest();
            yield return null;
        }

        /// Draws on the ground from place to place.
        public IEnumerator Line(params V2[] points)
        {
            HandTo(Right, points[0]);
            yield return null; yield return null;
            Right.SetPinch(true);
            yield return null; yield return null;
            for (int i = 1; i < points.Length; i++)
            {
                V2 d = points[i] - points[i - 1];
                int n = Mathf.Max(6, Mathf.CeilToInt(d.Length / 1.5f));
                for (int k = 1; k <= n; k++) { HandTo(Right, points[i - 1] + d * (k / (float)n)); yield return null; }
            }
            yield return null;
            Right.SetPinch(false);
            yield return null; yield return null;
            Rest();
            yield return null;
        }

        /// Does everything a player does in this scene and waits for the next one.
        public IEnumerator Play(string id, int gift = 1, string choice = null)
        {
            if (app.StageId != id) { Fail($"the scene is {app.StageId}, not {id}"); yield break; }
            switch (id)
            {
                case StageIds.Fitting: yield return Touch("fitting.door"); break;
                case StageIds.Room: yield return Touch("room.photo", 1); yield return Touch("room.letter", 1); yield return Touch("room.desk", 1); break;
                case StageIds.TenYears:
                    for (int i = 0; i < 40 && app.StageId == id && Error == null; i++)
                    {
                        if (Find("room.mouse", out _)) yield return Touch("room.mouse", 0.1f);
                        yield return Wait(1);
                    }
                    break;
                case StageIds.Update: yield return Touch("room.play"); break;
                case StageIds.Drink: yield return Touch("room.fridge"); yield return Touch("room.handle"); yield return Touch("room.can", 0.5f); break;
                case StageIds.Goddess:
                    // She asks for a line on the ground at the end of her words. Before that a line does nothing.
                    for (int i = 0; i < 40 && app.StageId == id && Error == null; i++) { yield return Line(new V2(36, 110), new V2(46, 118)); yield return Wait(4); }
                    break;
                case StageIds.Gifts: yield return Touch("gift." + gift, 1.7f); break;
                case StageIds.Race: yield return Touch("race." + (choice ?? "hearthfolk"), 1.2f); break;
                case StageIds.AboveTheWorld: yield return Touch("above.village"); break;
                case StageIds.End: yield return Touch("end.rest"); break;
                case StageIds.Title: yield return Touch("title." + (choice ?? "continue"), choice == "begin" ? 1.8f : 0.7f); break;
                case StageIds.Missions:
                    if (choice == "back") { yield return Touch("mission.back", 0.6f); break; }
                    yield return Touch("campaign." + choice.Split('.')[0], 1);
                    if (Error == null) yield return Touch("mission." + choice, 1);
                    break;
                case StageIds.Between: yield return Touch("between." + (choice ?? "next"), 0.7f); break;
                case StoryStages.Won: yield return Touch("won.on", 0.7f); break;
            }
            yield return Until(() => app.StageId != id, 120, "end of " + id);
        }

        // ---------------------------------------------------------------- battle

        UnitState Unit(int id) => Sim.Units.FirstOrDefault(u => u.Id == id);

        static bool KindOf(string word, out UnitKind kind)
        {
            word = word.ToLowerInvariant();
            if (word == "swordsmen") word = "swordsman";
            if (word == "spearmen") word = "spearman";
            return Enum.TryParse(word, true, out kind) || Enum.TryParse(word.TrimEnd('s'), true, out kind);
        }

        /// The one that is best seen: nearest to the middle of the view.
        public UnitState Nearest(UnitKind kind)
        {
            Vector3 f = S.Rig.Head.forward;
            return Sim.Units.Where(u => u.Kind == kind && u.Team == Team.Player && u.Activity != Activity.Held && u.Activity != Activity.Dying)
                .OrderByDescending(u => Vector3.Dot(f, (S.World.ToWorld(u.Pos) - Eyes).normalized)).FirstOrDefault();
        }

        /// Lifts one unit. Held then has its id.
        public int Held { get; private set; }

        public IEnumerator Lift(UnitKind kind)
        {
            UnitState u = Nearest(kind);
            if (u == null) { Fail("no " + kind + " to lift"); yield break; }
            int id = u.Id;
            for (int i = 0; i < 3; i++) { HandTo(Right, S.World.ToWorld(Unit(id).Pos) + Vector3.up * 0.9f); yield return null; }
            Right.SetPinch(true);
            for (int i = 0; i < 40 && Unit(id) != null && Unit(id).Activity != Activity.Held; i++)
            {
                if (i < 2) HandTo(Right, S.World.ToWorld(Unit(id).Pos) + Vector3.up * 0.9f);
                yield return null;
            }
            // Another one may have stood before it: any lifted unit is good.
            UnitState now = Sim.Units.FirstOrDefault(x => x.Activity == Activity.Held);
            Held = now?.Id ?? 0;
            if (Held == 0) Fail(kind + " was not lifted");
        }

        public IEnumerator Drop(Vector3 at)
        {
            Vector3 from = S.World.ToWorld(Unit(Held)?.Pos ?? S.World.ToSim(at));
            for (int i = 1; i <= 12; i++) { HandTo(Right, Vector3.Lerp(from, at, i / 12f)); yield return null; }
            yield return null; yield return null;
            Right.SetPinch(false);
            yield return null; yield return null; yield return null;
            Rest();
            yield return null;
        }

        public IEnumerator DropOnTree()
        {
            UnitState u = Unit(Held);
            if (u == null) { Fail("no unit in the hand"); yield break; }
            NodeState tree = Sim.Nodes.Where(n => n.Kind == ResourceKind.Wood && n.Amount > 0).OrderBy(n => (n.Pos - u.Pos).Length).First();
            yield return Drop(S.World.ToWorld(tree.Pos) + Vector3.up);
        }

        /// Sweeps the open hand over all units of a kind.
        public IEnumerator Select(UnitKind kind)
        {
            V2[] over = Sim.Units.Where(u => u.Kind == kind && u.Team == Team.Player && u.Activity != Activity.Dying).Select(u => u.Pos).ToArray();
            if (over.Length == 0) { Fail("no " + kind + " to select"); yield break; }
            HandTo(Right, over[0]);
            Right.Sweep = true;
            foreach (V2 p in over) { HandTo(Right, p); yield return null; yield return null; yield return null; }
            Right.Sweep = false;
            yield return null; yield return null;
            if (Battle.Selected.Count == 0) Fail("nothing was selected");
        }

        public IEnumerator Build(BuildingKind kind, V2 at)
        {
            string id = "palm." + kind.ToString().ToLowerInvariant();
            Vector3 p = default;
            hands.BuildPalmOpen = true;
            for (int i = 0; i < 30; i++) yield return null;          // the small models have grown
            yield return Until(() => Battle.TryGetTarget(id, out p), 5, id);
            if (Error != null) { hands.BuildPalmOpen = false; yield break; }
            Right.PinchPoint = p; Right.Aim = new Ray(Eyes, (p - Eyes).normalized);
            yield return null; yield return null;
            Right.SetPinch(true);
            yield return null; yield return null;
            hands.BuildPalmOpen = false;
            for (int i = 0; i < 6; i++) { HandTo(Right, at); yield return null; }
            Right.SetPinch(false);
            yield return null; yield return null; yield return null;
            Command c = Battle.LastCommand;
            if (c == null || c.Type != CommandType.Build) Fail($"{kind} was not put down: last command {c?.Type}, refusal {Battle.LastRefusal}");
            Rest();
            yield return null;
        }

        /// A free and level place near another place.
        public V2 FreePlace(BuildingKind kind, V2 near)
        {
            for (float r = 0; r < 60; r += 2)
                for (float a = 0; a < 6.28f; a += 0.3f)
                {
                    V2 p = Rules.Snap(kind, new V2(near.X + Mathf.Cos(a) * r, near.Z + Mathf.Sin(a) * r));
                    if (Sim.Map.CanPlace(kind, p, 0) && !Sim.Units.Any(u => (u.Pos - p).Length < 4)) return p;
                }
            return near;
        }

        public IEnumerator Wind(V2 at, V2 way)
        {
            HandTo(Right, at);
            // Hand upright, palm to the front, as a player holds it.
            Right.Palm = new Pose(Right.Palm.position, Quaternion.LookRotation(Vector3.up, -S.Rig.Head.forward));
            Right.Pose = PowerPose.OpenPalm;
            for (int i = 0; i < 6; i++) yield return null;
            Right.ThrowWind(new Vector3(way.X, 0, way.Z));
            yield return null; yield return null;
            Rest();
            yield return null;
        }

        // ---------------------------------------------------------------- a file of commands

        public IEnumerator RunFile(string file)
        {
            string[] lines = null;
            try { lines = File.ReadAllLines(file); } catch (Exception e) { Fail("cannot read the script: " + e.Message); }
            int number = 0;
            while (Error == null && number < lines.Length)
            {
                string line = lines[number++];
                int note = line.IndexOf('#');
                string[] w = (note >= 0 ? line.Substring(0, note) : line).Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (w.Length == 0) continue;
                if (w[0] == "quit") break;
                Debug.Log("CM SCRIPT " + number + ": " + string.Join(" ", w));
                IEnumerator run = null;
                try { run = One(w); } catch (Exception e) { Fail(e.Message); }
                if (run != null) yield return run;
                if (Error != null) { Debug.LogError("CM SCRIPT FAILED line " + number + ": " + Error); Application.Quit(4); yield break; }
            }
            if (Error != null) { Debug.LogError("CM SCRIPT FAILED " + Error); Application.Quit(4); yield break; }
            Debug.Log("CM SCRIPT DONE");
            Application.Quit(0);
        }

        static float Number(string word) => float.Parse(word, NumberStyles.Float, CultureInfo.InvariantCulture);
        static V2 Place(string word) { string[] p = word.Split(','); return new V2(Number(p[0]), Number(p[1])); }

        float Value(string name)
        {
            switch (name)
            {
                case "wood": return Sim.Player.Wood;
                case "food": return Sim.Player.Food;
                case "gold": return Sim.Player.Gold;
                case "units": return Sim.Units.Count(u => u.Team == Team.Player);
                case "life": return S.Run.Life;
                case "gift": return (int)S.Run.Gift;
                default: throw new ArgumentException("unknown value " + name);
            }
        }

        IEnumerator One(string[] w)
        {
            string A(int i) => i < w.Length ? w[i] : throw new ArgumentException("a word is missing after " + string.Join(" ", w));
            UnitKind kind;
            switch (w[0])
            {
                case "wait": return Wait(Number(A(1)));
                case "speed": Time.timeScale = Mathf.Clamp(Number(A(1)), 0.1f, 20); return null;
                case "touch": return Touch(A(1), w.Length > 2 ? Number(w[2]) : 0.2f);
                case "click": return Touch("room.mouse");
                case "look": (S.Rig as PlayerRig).Head.localRotation = Quaternion.Euler(-Number(A(2)), Number(A(1)), 0); return null;
                case "line": case "path": return Line(w.Skip(1).Select(Place).ToArray());
                case "lift": return KindOf(A(1), out kind) ? Lift(kind) : throw new ArgumentException("unknown unit " + w[1]);
                case "drop": return A(1) == "tree" ? DropOnTree() : Drop(S.World.ToWorld(Place(w[1])));
                case "select": return KindOf(A(1), out kind) ? Select(kind) : throw new ArgumentException("unknown unit " + w[1]);
                case "build": return Build((BuildingKind)Enum.Parse(typeof(BuildingKind), A(1), true), Place(A(2)));
                case "wind": return Wind(Place(A(1)), Place(A(2)));
                case "gift": S.Run.Gift = (GiftKind)(int)Number(A(1)); if (app.StageId == StageIds.Battle) app.GoTo(StageIds.Battle); return null;
                case "go": app.GoTo(A(1)); return null;
                case "play": return w.Length > 2 && !char.IsDigit(w[2][0]) ? Play(A(1), 1, w[2]) : Play(A(1), w.Length > 2 ? (int)Number(w[2]) : 1);
                case "mission": S.Flow.Play(A(1)); return Wait(0.1f);
                case "save": if (!S.Flow.Save()) Fail("it was not saved"); return null;
                case "leave": S.Flow.Leave(); return Wait(0.1f);
                case "restart": S.Flow.Restart(); return Wait(0.1f);
                case "continue": S.Flow.Continue(); return Wait(0.1f);
                case "win": SimDev.Win(Sim); return null;
                case "lose": SimDev.Lose(Sim); return null;
                case "shot": app.SavePicture(A(1)); return null;
                case "until":
                {
                    if (A(1) == "dark") return Until(() => app.Returning != null, w.Length > 2 ? Number(w[2]) : 60, "the dark after a death");
                    if (w[1] == "back") return Until(() => app.Returning == null, w.Length > 2 ? Number(w[2]) : 60, "the return");
                    string what = w[1], value = A(2); float limit = w.Length > 3 ? Number(w[3]) : 60;
                    if (what == "stage") return Until(() => app.StageId == value, limit, "scene " + value);
                    return Until(() => Value(what) >= Number(value), limit, what + " " + value);
                }
                case "expect":
                {
                    if (A(1) == "mission") { if (S.Run.MissionId != A(2)) Fail($"the mission is {S.Run.MissionId}, not {w[2]}"); return null; }
                    if (A(1) == "result") { if (!Sim.Result.ToString().Equals(A(2), StringComparison.OrdinalIgnoreCase)) Fail($"the war is {Sim.Result}, not {w[2]}"); return null; }
                    if (A(1) == "stage") { if (app.StageId != A(2)) Fail($"the scene is {app.StageId}, not {w[2]}"); return null; }
                    float now = Value(w[1]), than = Number(A(3));
                    bool good = A(2) == ">" ? now > than : w[2] == "<" ? now < than : w[2] == "=" && now == than;
                    if (!good) Fail($"{w[1]} is {now}, not {w[2]} {w[3]}");
                    return null;
                }
                default: return OneOfWar(w) ?? throw new ArgumentException("unknown command " + w[0]);
            }
        }
    }
}
