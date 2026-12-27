// The war in script runs and play tests: a whole mission without a person, what each people does with the hands, many units at once,
// a look at the place where something happens, and how long a picture takes. More commands for the files of ScriptRunner.cs:
//   auto 900                     the automatic player leads the war for 900 s of the war, or until it is won or lost
//   auto 900 15                  the same with time x 15 (this is the normal speed)
//   idle 900                     nobody does anything for so long, or until it is won or lost
//   until dark 60                waits until he has died and the dark is there       until back 60    until he lives again
//   expect result won            running, won or lost
//   follow                       goes to the place where the most happens        view 90,60 [near|command|sky]
//   sow 90,60                    seeds from the hand      pull tree | pull 90,60     pulls up a tree or a house of the Liraen
//   dig 90,60 110,70             a tunnel with one finger
//   prepare burrow               takes a building of the Dorrim from the palm        stamp 90,60    puts it into the ground
//   throw gorrak 110,70          warriors fly             banner 90,60 3             the banner is held high for 3 s
//   crowd 160                    so many people and enemies fight before his eyes
//   measure name 300             how long 300 pictures take, one eye and both eyes, into <shots folder>/name.txt
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CM.Contracts;
using CM.Core;
using CM.Missions;
using CM.Player;
using UnityEngine;

namespace CM.App
{
    public sealed partial class ScriptRunner
    {
        /// What the automatic player is doing now, for the log.
        public string Doing { get; private set; } = "";
        public const float AutoSpeed = 15;

        bool WarRuns => app.StageId == StageIds.Battle && app.Returning == null && Sim != null && Sim.Result == MatchResult.Running;

        // ---------------------------------------------------------------- a mission without a person

        /// The automatic player of the missions gives the commands, once before each step, exactly as in the tests of the rules.
        /// Everything is shown while it happens. seconds = time of the war. stop ends it earlier.
        /// every, picture: a picture of the place where the most happens after so many seconds each, with this name and the minute.
        public IEnumerator Auto(float seconds, float speed = AutoSpeed, Func<bool> stop = null, float every = 0, string picture = "")
        {
            if (!WarRuns) { Fail("there is no war to lead in scene " + app.StageId); yield break; }
            if (leader == null || led != Sim) { leader = new MissionPlayer(); led = Sim; }
            yield return War(seconds, speed, stop, s => { leader.Think(s); Doing = leader.Doing; }, every, picture);
        }
        MissionPlayer leader; ISim led;          // the same player goes on when a script leads the war in parts

        public IEnumerator Idle(float seconds, float speed = AutoSpeed, Func<bool> stop = null)
        {
            if (!WarRuns) { Fail("there is no war in scene " + app.StageId); yield break; }
            yield return War(seconds, speed, stop, null, 0, "");
        }

        IEnumerator War(float seconds, float speed, Func<bool> stop, Action<ISim> think, float every, string picture)
        {
            ISim war = Sim;
            float end = war.Time + seconds, next = every > 0 ? war.Time + every : float.MaxValue;
            Battle.BeforeStep = think; Battle.Speed = speed;
            try
            {
                while (WarRuns && war == Sim && war.Time < end && (stop == null || !stop()))
                {
                    yield return null;
                    if (war.Time < next || !WarRuns) continue;
                    next += every;
                    Battle.Speed = 1;
                    yield return View(Middle());
                    yield return Frames(12);
                    app.SavePicture($"{picture}-{war.Time / 60:00}min", 1280, 720);
                    Battle.Speed = speed;
                }
            }
            finally { Battle.BeforeStep = null; Battle.Speed = 1; }
            Debug.Log($"CM AUTO {war.Mission.Id}: {war.Result} at {war.Time / 60:0.0} minutes, life {war.Setup.Life}, {war.Units.Count(u => u.Team == Team.Player)} people, level {war.Player.HeroLevel}, age {war.Player.Age}");
        }

        // ---------------------------------------------------------------- where to look

        /// The place where the most happens: a fight, otherwise the greatest group of his people on their way, otherwise the Hall.
        public V2 Middle()
        {
            UnitState best = null; float most = 0;
            foreach (UnitState u in Sim.Units)
            {
                if (u.Team != Team.Player || u.Activity == Activity.Dying || u.Below) continue;
                float n = 0;
                foreach (UnitState o in Sim.Units)
                {
                    float d = (o.Pos - u.Pos).Length;
                    if (d < 14 && o.Activity != Activity.Dying) n += o.Team == Team.Enemy ? 4 : 0.5f;
                }
                if (n > most) { most = n; best = u; }
            }
            return best == null || most < 5 ? Sim.Heart : best.Pos;
        }

        /// He stands south of this place and looks at it, as at the start of a valley.
        public IEnumerator View(V2 at, ViewLevel level = ViewLevel.Command)
        {
            float back = level == ViewLevel.Near ? 17 : level == ViewLevel.Sky ? 120 : 34;
            Vector3 ground = S.World.ToWorld(new V2(at.X + 3, at.Z - back));
            ground.y = S.World.ToWorld(at).y;
            S.Rig.Blink(ground, 0, level);
            yield return null;
            for (int i = 0; i < 90 && Blinking; i++) yield return null;
        }

        // ---------------------------------------------------------------- what the peoples do with their hands

        /// Hands over a place on the ground, as a giant holds them.
        Vector3 Over(V2 at, float real) => S.World.ToWorld(at) + Vector3.up * real * S.Rig.Scale;

        public IEnumerator Sow(V2 at)
        {
            for (int i = 0; i < 12; i++) { HandTo(Right, Over(at, 0.2f)); Right.Seeds = S.World.ToWorld(at); yield return null; }
            Right.Seeds = null; Rest();
            yield return Frames(8);
        }

        /// The full-grown tree that is nearest to a place.
        public NodeState Tree(V2 near) => Sim.Nodes.Where(n => n.Kind == ResourceKind.Wood && n.Amount >= Rules.TreeWood).OrderBy(n => (n.Pos - near).Length).FirstOrDefault();

        /// A closed hand is pulled up over a tree or a house.
        public IEnumerator PullUp(V2 at)
        {
            HandTo(Right, at); yield return null; yield return null;
            Right.PullUp(S.World.ToWorld(at)); yield return null; yield return null;
            Rest();
            yield return Frames(6);
        }

        /// A house of the Liraen that was pulled up is led to its new place.
        public IEnumerator LeadTo(V2 to)
        {
            for (int i = 0; i < 6; i++) { HandTo(Right, to); yield return null; }
            Right.SetPinch(true); yield return null; yield return null; yield return null;
            Right.SetPinch(false); yield return null; yield return null; yield return null;
            Rest();
            yield return null;
        }

        public IEnumerator Dig(V2 from, V2 to)
        {
            for (int i = 0; i <= 24; i++) { V2 p = from + (to - from) * (i / 24f); HandTo(Right, p); Right.Finger = S.World.ToWorld(p); yield return null; }
            for (int i = 0; i < 4; i++) yield return null;
            Right.Finger = null; Rest();
            yield return Frames(20);
        }

        /// Takes a building from the palm into the hand (Dorrim). It is made while he carries it.
        public IEnumerator Prepare(BuildingKind kind)
        {
            string id = "palm." + kind.ToString().ToLowerInvariant();
            Vector3 p = default;
            hands.BuildPalmOpen = true;
            yield return Frames(30);
            yield return Until(() => Battle.TryGetTarget(id, out p), 5, id);
            if (Error != null) { hands.BuildPalmOpen = false; yield break; }
            Right.PinchPoint = p; Right.Aim = new Ray(Eyes, (p - Eyes).normalized);
            yield return Frames(2);
            Right.SetPinch(true); yield return Frames(3); Right.SetPinch(false); yield return Frames(3);
            hands.BuildPalmOpen = false; Rest();
            yield return Frames(3);
        }

        public IEnumerator Stamp(V2 at)
        {
            for (int i = 0; i < 8; i++) { HandTo(Right, Over(at, 0.35f - i * 0.03f)); Right.Pose = PowerPose.Fist; yield return null; }
            Right.Stamp(S.World.ToWorld(at)); yield return Frames(3);
            Rest();
            yield return Frames(3);
        }

        /// Lifts one of the chosen warriors and lets him go while the hand moves quickly: the others jump after him.
        public IEnumerator Throw(UnitKind kind, V2 to)
        {
            yield return Select(kind);
            if (Error != null) yield break;
            yield return Lift(kind);
            if (Error != null) yield break;
            UnitState u = Unit(Held);
            V2 way = to - u.Pos;
            float strong = Mathf.Lerp(1.4f, 3.4f, Mathf.InverseLerp(9, Rules.ThrowMax, way.Length));
            Vector3 speed = new Vector3(way.X, 0, way.Z).normalized * strong + Vector3.up * 0.4f;
            Vector3 from = S.World.ToWorld(u.Pos) + Vector3.up * 3;
            for (int i = 0; i < 6; i++) { HandTo(Right, from + speed * (i * 0.5f)); Right.PalmSpeedReal = speed; yield return null; }
            Right.Throw(speed); Right.SetPinch(false);
            yield return null; yield return null;
            Right.PalmSpeedReal = Vector3.zero; Rest();
            yield return Frames(3);
        }

        public IEnumerator HoldBanner(V2 at, float seconds, Action high = null)
        {
            bool told = false;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                HandTo(Right, Eyes + (S.Rig.Head.forward * 0.5f + S.Rig.Head.right * 0.18f) * S.Rig.Scale);
                Right.Pose = PowerPose.Fist; Right.Banner = S.World.ToWorld(at);
                if (!told && t > seconds * 0.6f) { told = true; high?.Invoke(); }
                yield return null;
            }
            Right.Banner = null; Rest();
            yield return Frames(3);
        }

        static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }

        // ---------------------------------------------------------------- many at once, and how long a picture takes

        /// Fills the valley up to so many units: his people and their enemies, face to face beside the Hall.
        public void Crowd(int all)
        {
            Race own = Sim.Setup.Race, other = Sim.Mission.EnemyRace;
            UnitKind[] Of(Race r) => Peoples.Units.Where(u => u.Race == r && Rules.Exists(u.Kind) && Rules.Of(u.Kind).Attack > 0 && Rules.Of(u.Kind).Age <= 2 && u.Role != UnitRole.Worker && u.Role != UnitRole.Hero && u.Role != UnitRole.Legend).Select(u => u.Kind).ToArray();
            UnitKind[] mine = Of(own), theirs = Of(other);
            V2 h = Sim.Heart;
            for (int i = 0; Sim.Units.Count < all && i < 700; i++)
            {
                var at = new V2(h.X + 14 + i % 16 * 2, h.Z - 16 + i / 16 * 2);
                if (at.X > Rules.MapSize - 4 || at.Z > Rules.MapSize - 4 || !Sim.Map.Walkable(at)) continue;
                SimDev.Spawn(Sim, i % 2 == 0 ? mine[i / 2 % mine.Length] : theirs[i / 2 % theirs.Length], i % 2 == 0 ? Team.Player : Team.Enemy, at);
            }
        }

        /// Whole pictures one after the other, each finished by the graphics card before the next one begins. That is stricter than a headset, where
        /// both work side by side. "Both eyes" draws everything twice, although the headset draws both eyes in one go: also stricter.
        public IEnumerator Measure(string name, int pictures, Action<string> done = null)
        {
            yield return Until(() => !(S.Art is IArtReady art) || art.Ready, 120, "all models");
            Camera left = S.Rig.Camera;
            float field = left.fieldOfView;
            bool byHand = Application.isBatchMode && !Application.isEditor;     // a built game without a window draws no camera by itself
            var report = new List<string>();
            foreach (int eyes in new[] { 1, 2 })
            {
                // Quest 2: 1832 x 1920 for each eye. The flat camera gets the wide view of a headset.
                var targets = new RenderTexture[eyes];
                for (int e = 0; e < eyes; e++) targets[e] = new RenderTexture(1832, 1920, 24) { antiAliasing = 4 };
                Camera right = null;
                left.fieldOfView = 96; left.targetTexture = targets[0];
                if (eyes == 2)
                {
                    right = new GameObject("Second eye").AddComponent<Camera>();
                    right.transform.SetParent(left.transform, false); right.transform.localPosition = new Vector3(0.064f, 0, 0);
                    right.CopyFrom(left); right.targetTexture = targets[1];
                }
                var one = new Texture2D(1, 1, TextureFormat.RGB24, false);
                yield return Frames(40);
                var ms = new List<float>(pictures); var scene = new List<float>(pictures);
                int sweeps = GC.CollectionCount(0);
                for (int i = 0; i < pictures; i++)
                {
                    var clock = System.Diagnostics.Stopwatch.StartNew();
                    yield return null;
                    if (byHand) { left.Render(); if (right != null) right.Render(); }
                    RenderTexture.active = targets[eyes - 1];
                    one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);          // waits for the graphics card
                    RenderTexture.active = null;
                    ms.Add((float)clock.Elapsed.TotalMilliseconds); scene.Add(app.StageMilliseconds);
                }
                sweeps = GC.CollectionCount(0) - sweeps;
                if (eyes == 2)                                          // the proof that the second eye was really drawn
                {
                    var seen = new Texture2D(1832, 1920, TextureFormat.RGB24, false);
                    RenderTexture.active = targets[1]; seen.ReadPixels(new Rect(0, 0, 1832, 1920), 0, 0); RenderTexture.active = null;
                    Directory.CreateDirectory(app.Options.ShotsFolder);
                    File.WriteAllBytes(Path.Combine(app.Options.ShotsFolder, name + "-second-eye.jpg"), seen.EncodeToJPG(85));
                    long light = 0; Color32[] all = seen.GetPixels32(); for (int i = 0; i < all.Length; i += 997) light += all[i].g;
                    UnityEngine.Object.Destroy(seen);
                    if (light / (all.Length / 997) < 8) throw new InvalidOperationException("the second eye is black, so the measured times mean nothing");
                }
                left.targetTexture = null; left.fieldOfView = field;
                if (right != null) UnityEngine.Object.Destroy(right.gameObject);
                foreach (RenderTexture t in targets) { t.Release(); UnityEngine.Object.Destroy(t); }
                UnityEngine.Object.Destroy(one);
                ms.Sort();
                report.Add($"CM FRAME {name} {Sim?.Setup.MissionId}, {Sim?.Units.Count} units, {(eyes == 1 ? "one eye" : "both eyes, drawn one after the other")}, {pictures} pictures of 1832 x 1920: average {ms.Average():0.0} ms, middle {ms[pictures / 2]:0.0}, 95 % under {ms[pictures * 95 / 100]:0.0}, worst {ms[pictures - 1]:0.0}; battle code {scene.Average():0.00} ms; memory sweeps {sweeps}");
            }
            string text = string.Join("\n", report);
            Debug.Log(text);
            Directory.CreateDirectory(app.Options.ShotsFolder);
            File.WriteAllText(Path.Combine(app.Options.ShotsFolder, name + ".txt"), text);
            done?.Invoke(text);
        }

        // ---------------------------------------------------------------- the commands of a file

        /// Null = this is no command of the war.
        IEnumerator OneOfWar(string[] w)
        {
            string A(int i) => i < w.Length ? w[i] : throw new ArgumentException("a word is missing after " + string.Join(" ", w));
            switch (w[0])
            {
                case "auto": return Auto(Number(A(1)), w.Length > 2 ? Number(w[2]) : AutoSpeed);
                case "idle": return Idle(Number(A(1)), w.Length > 2 ? Number(w[2]) : AutoSpeed);
                case "follow": return View(Middle());
                case "view": return View(Place(A(1)), w.Length > 2 ? (ViewLevel)Enum.Parse(typeof(ViewLevel), w[2], true) : ViewLevel.Command);
                case "sow": return Sow(Place(A(1)));
                case "pull": if (A(1) == "tree") { NodeState tree = Tree(Sim.Heart); if (tree == null) throw new ArgumentException("no full-grown tree"); return PullUp(tree.Pos); } return PullUp(Place(w[1]));
                case "dig": return Dig(Place(A(1)), Place(A(2)));
                case "prepare": return Prepare((BuildingKind)Enum.Parse(typeof(BuildingKind), A(1), true));
                case "stamp": return Stamp(Place(A(1)));
                case "throw": { string kind = A(1) == "gorrak" ? "GorrakWarrior" : w[1]; return KindOf(kind, out UnitKind k) ? Throw(k, Place(A(2))) : throw new ArgumentException("unknown unit " + w[1]); }
                case "banner": return HoldBanner(Place(A(1)), Number(A(2)));
                case "crowd": Crowd((int)Number(A(1))); return Wait(0.5f);
                case "measure": return Measure(A(1), w.Length > 2 ? (int)Number(w[2]) : 300);
                default: return null;
            }
        }
    }
}
