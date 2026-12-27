// S12, the valley: shows the simulation and turns the hands of the player into commands (DESIGN.md 5, 8.3, 9).
//
// FOR CM.App
//   Done               the valley is won and the totem has fallen.
//   LifeEnded          the Hall has fallen, or the player asked at the shrine to go back. Run ReturnScene, then call ReturnTo(Chosen).
//   Anchors            1 to 3 copies in the order of the valley's time. Before the first real anchor it holds the start of the valley.
//   AnchorPictures     a small picture of the valley for each anchor, same order. AnchorNumbers: 0 = start, 1 to 3 = A1 to A3.
//   Speed, Paused      developer key P, headset taken off.
//   Snapshot           what a save needs. Enter goes on from Run.Resume when it is set.
//   Exit               leaves the valley for the last scene. After a victory the land goes on by itself (Aftermath): the last raiders run away.
//                      Call Clear when nobody needs it any more.
//   Menu               the menu button opens it here in the war (WarMenu). It asks Services.Flow for saving, beginning again and leaving.
//   Field of the mouse hand: CM.Player needs the ground, give it s.World.RayToGround.
using System;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CM.Battle
{
    public sealed class BattleStage : IStage
    {
        const int MostSteps = 16;                // in one frame; at 90 pictures per second that is far more than time x 16 needs
        const float WonSeconds = 5f, NodesEvery = 0.2f, HitSoundsEvery = 0.2f;

        readonly Func<MatchSetup, ISim> makeSim;
        readonly List<ISim> anchors = new List<ISim>(3);
        readonly List<int> anchorNumbers = new List<int>(3);
        readonly List<Texture2D> anchorPictures = new List<Texture2D>(3);
        readonly List<SimEvent> events = new List<SimEvent>(64);

        Field field; Finder finder;
        UnitViews units; BuildingViews buildings; Effects effects; HandWork left, right; BuildPalm palm; BuildingPanel panel; Powers powers;
        WristDisplay wrist; Heart heart; Memory memory; Tutorial tutorial; SkyBanners banners; VillageLife village; Shrine shrine;
        LandTool tool; PeopleWork people; Passages passages; MissionBoard board; WarMenu menu; Aftermath aftermath;
        bool quiet;
        ValleyMap valley;
        float time, wonFor, nodesWait, hitWait; int hitSounds;
        Vector3 homeAt; float homeYaw; ViewLevel homeLevel;

        public BattleStage(Func<MatchSetup, ISim> makeSim) { this.makeSim = makeSim; }

        public string Id => StageIds.Battle;
        public ISim Sim { get; private set; }
        public IReadOnlyList<ISim> Anchors => anchors;
        public IReadOnlyList<int> AnchorNumbers => anchorNumbers;
        public IReadOnlyList<Texture2D> AnchorPictures => anchorPictures;
        public bool Done => Sim != null && Sim.Result == MatchResult.Won && wonFor > WonSeconds;
        public bool LifeEnded => Sim != null && (Sim.Result == MatchResult.Lost || shrine.Asked);
        /// Time of the valley against real time: 1, 4, 16 with the developer key P.
        public float Speed = 1;
        public bool Paused;
        /// Called before each step of the war: an automatic player for tests and script runs gives its orders here.
        public Action<ISim> BeforeStep;
        /// Small pictures of the anchors are made with a camera. Tests without graphics switch it off.
        public bool MakePictures = true;
        /// Counted over all lives of this valley, for the numbers of the last scene.
        public int EnemiesBeaten { get; private set; }
        public int UnitsLost { get; private set; }

        /// A place to pinch, for script mode and play tests: "palm.house" while the building palm is open, "shrine".
        public bool TryGetTarget(string id, out Vector3 point)
        {
            point = default;
            Item item = field == null ? null : id == "shrine" ? shrine.Item : id.StartsWith("palm.") ? palm.ItemOf(id.Substring(5)) : null;
            if (item == null || !item.Active) return false;
            point = item.At;
            return true;
        }

        // For the numbers of F1, for script mode and tests.
        public Command LastCommand => field.LastCommand;
        public RefuseReason LastRefusal => field.LastRefusal;
        public int TutorialStep => tutorial.Running ? tutorial.Step + 1 : 0;
        public IReadOnlyList<int> Selected => field.Selected;
        internal Field Field => field;
        internal HandWork HandOf(Side side) => side == Side.Left ? left : right;
        internal BuildPalm Palm => palm;
        internal BuildingPanel Panel => panel;
        internal Tutorial Tutorial => tutorial;
        internal Memory Memory => memory;
        internal WristDisplay Wrist => wrist;
        internal Powers Powers => powers;
        internal SkyBanners Banners => banners;
        internal Heart Heart => heart;
        internal Shrine Shrine => shrine;
        internal LandTool Tool => tool;
        internal PeopleWork People => people;
        internal Passages Passages => passages;
        internal MissionBoard Board => board;
        internal WarMenu Menu => menu;
        internal Aftermath Aftermath => aftermath;
        public bool MenuOpen => menu != null && menu.Open;

        public void Enter(Services s)
        {
            Clear();
            BattleSnapshot resume = s.Run.Resume;
            s.Run.Resume = null;
            Sim = resume != null ? resume.Now : makeSim(new MatchSetup { MissionId = s.Run.MissionId, WavesWaitForTutorial = s.Run.MissionId == "hearth.1", Gift = s.Run.Gift, Race = s.Run.Race, Life = s.Run.Life, HeroLevel = s.Run.HeroLevel, HeroXp = s.Run.HeroXp });
            valley = ValleyData.MapOf(Sim.Setup.ValleyId);
            s.World.Show(Sim.Setup.ValleyId, Sim.Map);

            field = new Field { S = s, Sim = Sim, Gestures = s.Hands as IHandGestures, People = s.Hands as IPeopleHands, Mood = s.World as IValleyMood, Motion = s.Art as IArtMotion };
            field.Root = new GameObject("Battle").transform;
            field.AtRig = new GameObject("BattleAtRig").transform;
            field.AtRig.SetParent(s.Rig.Root, false);
            field.Marks = new QuadBatch("Marks", field.Root, 9000, -10, -1) { World = s.World };
            field.Air = new QuadBatch("Air", field.Root, 3000, 0, 0) { World = s.World };
            field.Notes[0] = new HandNote(field, Side.Left); field.Notes[1] = new HandNote(field, Side.Right);
            field.Mood?.SetNodes(Sim.Nodes);
            field.Mood?.SetHour(1);
            // Going on from the title: the grey of the shrine would lie over this land until the mission says where its glass begins.
            if (valley.Data.Climate == Climate.GlassEdge) field.Mood?.SetFading(0);

            finder = new Finder(field);
            field.Units = units = new UnitViews(field);
            field.Buildings = buildings = new BuildingViews(field);
            field.Effects = effects = new Effects(field);
            powers = new Powers(field, finder);
            heart = new Heart(field);
            board = new MissionBoard(field, valley.Data.Climate);
            wrist = new WristDisplay(field, powers, heart, board);
            tool = new LandTool(field, finder);
            palm = new BuildPalm(field, finder, tool);
            passages = new Passages(field);
            left = new HandWork(field, finder, Side.Left); right = new HandWork(field, finder, Side.Right);
            left.Other = right; right.Other = left;
            people = new PeopleWork(field, finder, tool, passages, left, right);
            powers.KeepsWind = people.KeepsWind; powers.TakesFist = people.TakesFist;
            left.Throws = right.Throws = people.Throw; left.Passages = right.Passages = passages;
            panel = new BuildingPanel(field, finder, people);
            menu = new WarMenu(field);
            left.OpenBuilding = right.OpenBuilding = panel.Open;
            left.CloseMenus = right.CloseMenus = panel.Close;
            memory = new Memory(field);
            tutorial = new Tutorial(field, left, right, palm, powers);
            banners = new SkyBanners(field, TakeGroup);
            village = new VillageLife(field);
            shrine = new Shrine(field, valley.Data.Shrine);

            Look(true);
            FindHome();
            // S11 has already put the player above the valley. Only a start without the story needs a blink.
            if (s.Rig.Level == ViewLevel.Human || !InValley(s.Rig.Head.position)) s.Rig.Blink(homeAt, homeYaw, homeLevel);
            BuildingView hall = buildings.FindRole(BuildingRole.Hall, Team.Player);
            if (resume != null) GoOnFrom(resume);
            // The first anchor is set when the lessons are over. A save from before it begins them again, or the raiders would never come.
            bool lessons = hall != null && Sim.Setup.WavesWaitForTutorial && Sim.Setup.Life == 1 && !anchorNumbers.Exists(n => n > 0);
            if (hall != null) village.Make(hall.Pos);
            if (lessons) tutorial.Begin(hall.Pos, resume == null);
            if (resume == null) Keep(0);
            if (resume == null && !lessons && Sim.Setup.Life == 1) board.Begin();
            board.Tick(0, 0);
            field.Marks.Send(); field.Air.Send();
        }

        static bool InValley(Vector3 p) => p.x > -40 && p.z > -40 && p.x < 296 && p.z < 296;

        /// South of the Hall, looking north: the village lies 40 degrees below the eyes, the river and the mountains behind it.
        void FindHome()
        {
            V2 hall = Sim.Heart;
            homeAt = field.S.World.ToWorld(new V2(hall.X + 6, hall.Z - 34));
            homeAt.y = field.S.World.ToWorld(hall).y;
            homeYaw = 0; homeLevel = ViewLevel.Command;
        }

        void Look(bool jump)
        {
            units.Capture(Sim, jump);
            buildings.Capture(Sim, jump);
        }

        void TakeGroup(Side side, List<int> ids)
        {
            field.Selected.Clear();
            foreach (UnitView v in units.All) v.Selected = false;
            bool soldiers = false;
            foreach (int id in ids) { UnitView v = units.Find(id); if (v != null && Facts.Soldier(v.Kind)) soldiers = true; }
            foreach (int id in ids)
            {
                UnitView v = units.Find(id);
                if (v == null || !v.There || Facts.Soldier(v.Kind) != soldiers) continue;
                v.Selected = true; field.Selected.Add(id);
            }
            field.Ordered = false;
            field.S.Audio.Play(SoundIds.Hello(field.Race), field.Hand(side).PinchPoint);
        }

        /// Everything that a hand has begun is put back. The war stands still, only the menu answers.
        void OpenMenu()
        {
            left.PutBack(); right.PutBack(); panel.Close(); palm.Cancel(); tool.Cancel(); people.LetGo(); powers.HealChosen = false;
            menu.SkipLessons = tutorial.Running ? tutorial.Skip : (Action)null;
            menu.Toggle();
        }

        void TickMenu(float deltaTime)
        {
            field.Marks.Clear(); field.Air.Clear();
            units.Draw(Mathf.Clamp01(time / Rules.StepSeconds), deltaTime, 0);
            buildings.Draw(Mathf.Clamp01(time / Rules.StepSeconds), deltaTime, 0);
            field.Marks.Clear(); field.Air.Clear();             // no bars and rings: only the menu
            menu.Tick(deltaTime);
            if (field == null) return;                          // he left
            field.Marks.Send(); field.Air.Send();
        }

        // ---- every frame ----

        public void Tick(float deltaTime)
        {
            if (field == null) return;
            field.Clock += deltaTime;
            field.WindNow = WindOfWorld();
            Vector3 level = field.S.Rig.Head.right; level.y = 0;
            if (level.sqrMagnitude > 0.1f) Label.Right = level.normalized;
            if (Paused) return;
            if (field.S.Hands.MenuDown && (menu.Open || Sim.Result == MatchResult.Running && !shrine.Asked)) { if (menu.Open) menu.Close(); else OpenMenu(); }
            if (menu.Open) { TickMenu(deltaTime); return; }

            float flow = Speed * (palm.Slow ? BuildPalm.SlowTime : 1);
            float played = 0;
            if (Sim.Result != MatchResult.Lost && !shrine.Asked)
            {
                time += deltaTime * flow;
                int steps = 0;
                while (time >= Rules.StepSeconds && steps++ < MostSteps)
                {
                    time -= Rules.StepSeconds; played += Rules.StepSeconds;
                    BeforeStep?.Invoke(Sim);
                    Sim.Step();
                    Look(false);
                    Events();
                    memory.Watch(Sim);
                    if (Sim.Result == MatchResult.Lost) break;
                }
                if (time > Rules.StepSeconds) time = 0;             // a very slow computer: the war waits, it does not jump
                played = deltaTime * flow;
            }
            if (Sim.Result == MatchResult.Won) wonFor += deltaTime;
            Forget();

            field.Marks.Clear(); field.Air.Clear();
            hitWait -= deltaTime; if (hitWait <= 0) { hitWait = HitSoundsEvery; hitSounds = 0; }
            nodesWait -= deltaTime; if (nodesWait <= 0) { nodesWait = NodesEvery; field.Mood?.SetNodes(Sim.Nodes); Sounds(); }

            if (field.Gestures != null && field.Gestures.ClearSelectionDown) { right.ClearSelection(true); panel.Close(); palm.Cancel(); tool.Cancel(); powers.HealChosen = false; }
            palm.Tick(deltaTime);
            tool.Tick(deltaTime);
            people.Tick(deltaTime, played);
            panel.Tick(deltaTime);
            village.Tick(deltaTime);
            shrine.Tick(deltaTime);
            foreach (HandWork h in Both)
            {
                Side side = h == left ? Side.Left : Side.Right;
                bool heals = powers.HealChosen && side == field.Off && field.Hand(side).Source == HandSourceKind.Controller;
                h.Digs = people.Digs(side);
                h.TakenByMenu = palm.Hand == side || tool.Hand == side && !tool.Yields || people.Uses(side) || panel.FlagHand == side || village.Holds(side) || heals || palm.Open && side == field.Off;
                h.NoSweep = powers.HealChosen;
                h.Tick(deltaTime);
            }
            powers.Tick(deltaTime, played, left, right);
            units.Draw(Mathf.Clamp01(time / Rules.StepSeconds), deltaTime, played);
            buildings.Draw(Mathf.Clamp01(time / Rules.StepSeconds), deltaTime, played);
            passages.Tick(deltaTime, played);
            banners.Tick(deltaTime);
            effects.Draw(deltaTime);
            tutorial.Tick(deltaTime);
            board.Wait = tutorial.Running; board.High = panel.IsOpen;
            if (!LifeEnded) { quiet = false; board.Tick(deltaTime, played); }
            else if (!quiet) { quiet = true; board.Silence(); }
            memory.Tick(deltaTime);
            heart.Tick(deltaTime);
            wrist.Tick(deltaTime);
            field.Notes[0].Draw(deltaTime); field.Notes[1].Draw(deltaTime);
            field.Marks.Send(); field.Air.Send();

            RunState run = field.S.Run;
            run.HeroLevel = Sim.Player.HeroLevel; run.HeroXp = Sim.Player.HeroXp;
        }

        HandWork[] both;
        HandWork[] Both => both ?? (both = new[] { left, right });

        static Vector3 WindOfWorld()
        {
            Vector4 w = Shader.GetGlobalVector(ShaderNames.Wind);
            return new Vector3(w.x, 0, w.z) * w.w;
        }

        /// Fallen units leave the selection.
        void Forget()
        {
            for (int i = field.Selected.Count - 1; i >= 0; i--)
            {
                UnitView v = units.Find(field.Selected[i]);
                if (v != null && v.Alive) continue;
                if (v != null) v.Selected = false;
                field.Selected.RemoveAt(i);
            }
        }

        void Sounds()
        {
            V2 p = field.S.World.ToSim(field.Eyes);
            float near = Mathf.Clamp01(1 - valley.DistanceToRiver(p.X, p.Z) / 90f);
            field.S.Audio.SetLoop("amb.river", near > 0.02f, 0.1f + 0.5f * near);
        }

        // ---- what happened in the war ----

        void Events()
        {
            events.Clear();
            Sim.DrainEvents(events);
            for (int i = 0; i < events.Count; i++) One(events[i]);
        }

        void One(in SimEvent e)
        {
            Vector3 at = field.S.World.ToWorld(e.Pos);
            switch (e.Type)
            {
                case SimEventType.UnitSpawned: if (Sim.Tick > 1) effects.Dust(at, 0.8f, 6, Paint.Dust); break;
                case SimEventType.UnitDied: Died(e, at); break;
                case SimEventType.UnitReborn:
                    UnitsLost--;
                    effects.Burst(at + Vector3.up, Paint.Warm, 26, 4, 0.22f, 1.1f, 2);
                    effects.Fade(e.Pos, 1.2f, 1.2f, Paint.Warm, Mark.Ring, 2.5f, 1);
                    field.S.Audio.Play("power.heal", at, 0.6f);
                    break;
                case SimEventType.UnitHit: Hit(e, at); break;
                case SimEventType.ProjectileFired: Shot(e, at); break;
                case SimEventType.BuildingPlaced:
                    field.S.Audio.Play("work.build", at);
                    if (Kind(e.A) != Team.Enemy && Facts.Is((BuildingKind)e.B, BuildingRole.House)) tutorial.HousePlaced();
                    break;
                case SimEventType.BuildingDone: field.S.Audio.Play("building.done", at); break;
                case SimEventType.AnchorSet: Keep(e.A); break;
                case SimEventType.AgeReached:
                    field.S.Audio.Play("horn.age", at);
                    field.Tell(field.Main, Facts.NameOfAge(e.A), Paint.Gold, 3);
                    effects.Burst(at + Vector3.up * 9, Paint.Gold, 60, 9, 0.35f, 2.2f, 5);
                    break;
                case SimEventType.LevelUp: LevelUp(e.A); break;
                case SimEventType.Hint: board.Hint(e.A); break;
                case SimEventType.GoalChanged: board.Goal(e); break;
                case SimEventType.MissionSign: board.MissionSign(e); break;
                case SimEventType.WeatherChanged: if (e.A == (int)WeatherKind.Storm && e.Value > 0) field.S.Audio.Play("weather.thunder", field.Eyes + Vector3.up * 20, 0.7f); break;
                case SimEventType.TreePlanted:
                    field.S.Audio.Play("tree.plant", at);
                    effects.Burst(at + Vector3.up * 0.4f, Paint.Leaf, 10, 2.5f, 0.14f, 0.8f, 4);
                    effects.Fade(e.Pos, 0.6f, 0.9f, Paint.Leaf.With(0.9f), Mark.Ring, 2, 0.6f);
                    break;
                case SimEventType.TreeWoke:
                    field.S.Audio.Play("tree.wake", at);
                    effects.Dust(at, 1.8f, 22, Paint.Dust);
                    effects.Burst(at + Vector3.up * 4, Paint.Leaf, 40, 4, 0.2f, 1.8f, 3);
                    effects.Burst(at, Paint.Wood, 14, 5, 0.22f, 1, 10, 0, Mark.Solid);
                    break;
                case SimEventType.BuildingRose: field.S.Audio.Play("building.rise", at); effects.Dust(at, 5, 26, Paint.Dust); break;
                case SimEventType.BuildingSettled: field.S.Audio.Play("building.settle", at); effects.Dust(at, 5, 26, Paint.Dust); break;
                case SimEventType.BuildingStamped: Stamped(e, at); break;
                case SimEventType.PassageOpened:
                    field.S.Audio.Play("tunnel.open", at); field.S.Audio.Play("tunnel.open", field.S.World.ToWorld(e.Pos2), 0.8f);
                    effects.Dust(at, 2.5f, 20, Paint.Dust); effects.Dust(field.S.World.ToWorld(e.Pos2), 2.5f, 20, Paint.Dust);
                    break;
                case SimEventType.PassageUsed: field.S.Audio.Play("tunnel.walk", at, 0.4f); effects.Dust(at, 0.7f, 4, Paint.Dust); break;
                case SimEventType.UnitsThrown: field.S.Audio.Play("unit.thrown", at); effects.Dust(at, 0.8f, 8, Paint.Dust); break;
                case SimEventType.UnitLanded:
                    field.S.Audio.Play("unit.land", at);
                    effects.Dust(at, 1.2f, 14, Paint.Dust);
                    effects.Fade(e.Pos, 0.6f, 0.6f, (e.B > 0 ? Paint.Fire : Paint.Dust).With(0.9f), Mark.Ring, Rules.ThrowRadius, 0.6f);
                    if (e.B > 0) effects.Burst(at + Vector3.up, Paint.Fire, 14, 6, 0.18f, 0.6f, 9);
                    break;
                case SimEventType.BannerRaised: if (e.A == 1) { field.S.Audio.Play("banner.raise", at); effects.Fade(e.Pos, 1, 1.2f, Paint.Gold.With(0.9f), Mark.Ring, Rules.BannerRadius, 0.6f); } break;
                case SimEventType.GateMoved: field.S.Audio.Play("gate.move", at); break;
                case SimEventType.UnitLeft: effects.Dust(at, 0.6f, 5, Paint.Dust); break;
                case SimEventType.PowerCast:
                    powers.Worked(e);
                    if (e.A == (int)PowerKind.Wind) tutorial.Wind(e.Pos, e.Pos2, Rules.WindRange);
                    break;
                case SimEventType.WaveStarted: WaveComes(e, at); break;
                case SimEventType.Refused: Refused(e); break;
                case SimEventType.Won:
                    field.S.Audio.Play("win", field.Eyes);
                    effects.Burst(at + Vector3.up * 3, Paint.Gold, 80, 12, 0.4f, 2.5f, 6);
                    foreach (UnitView v in units.All) v.Selected = false;
                    field.Selected.Clear(); panel.Close(); palm.Cancel(); tool.Cancel(); people.LetGo(); tutorial.Stop();
                    break;
                case SimEventType.Lost:
                    left.Forget(); right.Forget(); panel.Close(); palm.Cancel(); tool.Cancel(); people.LetGo(); tutorial.Stop();
                    break;
            }
        }

        Team Kind(int building) { BuildingView b = buildings.Find(building); return b == null ? Team.Player : b.Team; }

        void Died(in SimEvent e, Vector3 at)
        {
            field.S.Audio.Play("unit.fall", at);
            effects.Dust(at, 0.7f, 8, Paint.Dust);
            UnitView v = units.Find(e.A);
            if (v != null) { if (v.Team == Team.Enemy) EnemiesBeaten++; else UnitsLost++; }
            if (v != null && v.Team == Team.Enemy)       // a little light goes from the fallen raider to the hero: his XP
                for (int k = 0; k < 5; k++) effects.Mote(at + Vector3.up * (0.6f + k * 0.25f), Paint.Gold, 0.16f, 5 + k, 1.1f);
        }

        void Hit(in SimEvent e, Vector3 at)
        {
            units.Flash(e.A);
            if (e.B != 0) board.Hit();
            if (hitSounds++ > 4) return;
            UnitView by = units.Find(e.B);
            bool building = buildings.Find(e.A) != null;
            string sound = by == null ? "hit.arrow" : Facts.HitSound(by.Kind, building);
            if (e.B != 0) field.S.Audio.Play(sound, at, 0.7f);
            if (field.S.Rig.Level != ViewLevel.Sky) effects.Burst(at + Vector3.up * 1.1f, building ? Paint.Dust : Paint.Warm, 4, 3, 0.12f, 0.35f, 6, building ? 0 : 1);
        }

        void Shot(in SimEvent e, Vector3 at)
        {
            UnitView from = units.Find(e.A);
            BuildingView tower = from == null ? buildings.Find(e.A) : null;
            Vector3 start = from != null ? from.Top : at + Vector3.up * (tower != null ? 5 + tower.Lift : 5);
            effects.Shoot(start, field.S.World.ToWorld(e.Pos2) + Vector3.up, e.B, from != null ? Facts.Shoots(from.Kind) : tower != null ? Facts.Shoots(tower.Kind) : Missile.Arrow);
        }

        void Stamped(in SimEvent e, Vector3 at)
        {
            float size = Facts.SizeOf((BuildingKind)e.B);
            field.S.Audio.Play("building.stamp", at);
            effects.Dust(at, size * 0.7f, 40, Paint.Dust);
            effects.Burst(at + Vector3.up * 0.5f, Paint.Copper, 40, 8, 0.24f, 1, 9);
            effects.Fade(e.Pos, size * 0.5f, 0.8f, Paint.Copper.With(0.95f), Mark.Ring, size, 0.7f);
            foreach (Side side in new[] { Side.Left, Side.Right }) field.Hand(side).Pulse(0.8f, 0.2f);
        }

        void LevelUp(int now)
        {
            string gives = now == 2 ? "Healing" : now == 3 ? "Meteor" : "Stronger powers";
            field.Tell(field.Main, "Level " + now + "\n" + gives, Paint.Gold, 4);
            field.S.Audio.Play("level.up", field.Eyes);
            field.Hand(field.Main).Pulse(0.8f, 0.3f);
            Vector3 p = field.Hand(field.Main).Palm.position;
            effects.Burst(p, Paint.Gold, 30, 0.35f * field.Scale, 0.007f * field.Scale, 1.2f, 0.25f * field.Scale);
        }

        void WaveComes(in SimEvent e, Vector3 at)
        {
            tutorial.Stop(); board.Hit();
            memory.WaveSeen(e.A, Sim.Time, e.Pos);
            field.S.Audio.Play("horn.enemy", at);
            // Birds rise from the forest next to the way of the raiders.
            V2 nest = e.Pos; float most = float.MaxValue;
            foreach (Forest f in valley.Data.Forests)
            {
                float d = (f.Area.Centre - e.Pos).Length;
                if (d < most) { most = d; nest = f.Area.Centre; }
            }
            effects.Birds(nest);
            effects.Fade(e.Pos, 5, 6, Paint.Enemy.With(0.9f), Mark.Ring, 1.5f, 0.5f);
        }

        float refusedAt = -10; RefuseReason refusedWhy;
        void Refused(in SimEvent e)
        {
            field.LastRefusal = e.Reason;
            var type = (CommandType)e.A;
            left.Refused(type, e.B); right.Refused(type, e.B);
            if (refusedWhy == e.Reason && field.Clock - refusedAt < 0.7f) return;
            refusedAt = field.Clock; refusedWhy = e.Reason;
            string text = Facts.Say(e.Reason);
            if (type == CommandType.AdvanceAge && e.Reason == RefuseReason.Locked) text = "Needs a barracks\nand a storehouse";
            else if (type == CommandType.AdvanceAge && e.Reason == RefuseReason.WrongTarget) text = "Already on the way";
            else if (type == CommandType.Train && e.Reason == RefuseReason.Blocked) text = "Queue is full";
            else if (type == CommandType.Lift && e.Reason == RefuseReason.Cooldown) text = "One moment";
            else if (type == CommandType.Drop && e.Reason == RefuseReason.Blocked) text = "Not here";
            else if (type == CommandType.WakeTree) text = e.Reason == RefuseReason.NotReady ? "Still growing" : e.Reason == RefuseReason.WrongTarget ? "No tree here" : e.Reason == RefuseReason.NeedsAge ? Facts.NeedsAge(Rules.Of(UnitKind.WalkingTree).Age) : text;
            else if (type == CommandType.MoveBuilding && e.Reason == RefuseReason.NotReady) text = "Not built yet";
            else if (type == CommandType.PrepareBuilding && e.Reason == RefuseReason.WrongTarget) text = "Your hand is full";
            else if (type == CommandType.StampBuilding && e.Reason == RefuseReason.Blocked) text = "Not here.\nNear your own houses";
            else if (type == CommandType.StampBuilding && e.Reason == RefuseReason.NotReady) text = "Not ready yet";
            else if (type == CommandType.ThrowUnits) text = e.Reason == RefuseReason.Cooldown ? "He is still dizzy" : e.Reason == RefuseReason.Blocked ? "Not there" : "Too heavy";
            else if (type == CommandType.UsePassage && e.Reason == RefuseReason.WrongTarget) text = "No way below";
            field.Refuse(field.LastSide, text);
        }

        // ---- saving (BattleSnapshot) ----

        /// Everything that is needed to go on later, as copies. Null while there is no war to save (before it, after it, in the dark).
        public BattleSnapshot Snapshot()
        {
            if (field == null || Sim == null || Sim.Result != MatchResult.Running || LifeEnded) return null;
            var shot = new BattleSnapshot { Now = Sim.Copy(), EnemiesBeaten = EnemiesBeaten, UnitsLost = UnitsLost };
            for (int i = 0; i < anchors.Count; i++)
                shot.Moments.Add(new BattleMoment { Sim = anchors[i], Number = anchorNumbers[i], Picture = anchorPictures[i] == null ? null : anchorPictures[i].EncodeToPNG() });
            return shot;
        }

        void GoOnFrom(BattleSnapshot shot)
        {
            foreach (BattleMoment m in shot.Moments)
            {
                Texture2D picture = null;
                if (m.Picture != null && MakePictures)
                {
                    picture = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "Anchor", hideFlags = HideFlags.DontSave };
                    if (!picture.LoadImage(m.Picture)) { Things.Remove(picture); picture = null; }
                }
                anchors.Add(m.Sim); anchorNumbers.Add(m.Number); anchorPictures.Add(picture);
            }
            if (anchors.Count == 0) Keep(0);
            EnemiesBeaten = shot.EnemiesBeaten; UnitsLost = shot.UnitsLost;
        }

        // ---- Return by Death ----

        /// Keeps an exact copy of this moment. number 0 is only the start of the valley; the first real anchor takes its place.
        void Keep(int number)
        {
            int at = anchorNumbers.IndexOf(number);
            if (at < 0 && number > 0) at = anchorNumbers.IndexOf(0);
            Texture2D picture = Picture();
            if (at >= 0)
            {
                if (anchorPictures[at] != null) Things.Remove(anchorPictures[at]);
                anchors.RemoveAt(at); anchorNumbers.RemoveAt(at); anchorPictures.RemoveAt(at);
            }
            int i = 0;
            while (i < anchors.Count && anchors[i].Time <= Sim.Time) i++;
            anchors.Insert(i, Sim.Copy()); anchorNumbers.Insert(i, number); anchorPictures.Insert(i, picture);
            if (number > 0 && field.Clock > 0) field.S.Audio.Play("letters.tick", field.Eyes, 0.5f);
        }

        Texture2D Picture()
        {
            if (!MakePictures || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
            const int Size = 256;
            var go = new GameObject("AnchorCamera");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false; camera.GetUniversalAdditionalCameraData().allowXRRendering = false;
            camera.fieldOfView = 50; camera.nearClipPlane = 1; camera.farClipPlane = 3000;
            Vector3 hall = field.S.World.ToWorld(Sim.Heart);
            go.transform.position = hall + new Vector3(-6, 34, -44);
            go.transform.LookAt(hall + new Vector3(4, 0, 12));
            var target = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            camera.targetTexture = target;
            foreach (GameObject o in new[] { field.AtRig.gameObject, field.Marks.Object, field.Air.Object }) o.SetActive(false);     // only the valley, no texts and marks
            // The camera stands near the head of the giant: his hands and the dark ball of a Blink around his eyes must not be in the picture.
            Renderer[] body = System.Array.FindAll(field.S.Rig.Root.GetComponentsInChildren<Renderer>(), r => !r.forceRenderingOff);
            foreach (Renderer r in body) r.forceRenderingOff = true;
            camera.Render();
            foreach (Renderer r in body) r.forceRenderingOff = false;
            foreach (GameObject o in new[] { field.AtRig.gameObject, field.Marks.Object, field.Air.Object }) o.SetActive(true);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = target;
            var picture = new Texture2D(Size, Size, TextureFormat.RGB24, false) { name = "Anchor", hideFlags = HideFlags.DontSave };
            picture.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            picture.Apply();
            RenderTexture.active = before;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Things.Remove(go);
            return picture;
        }

        /// Goes on from a copy of this anchor in the next life. He keeps his level and XP, his gift, and what he remembers.
        public void ReturnTo(int anchor)
        {
            RunState run = field.S.Run;
            int level = Sim.Player.HeroLevel, xp = Sim.Player.HeroXp, life = Sim.Setup.Life + 1;
            left.Forget(); right.Forget(); right.ClearSelection(false);
            panel.Close(); palm.Cancel(); tool.Cancel(); people.Clear(); passages.Clear(); board.Clear(); powers.Clear(); effects.Clear(); heart.Clear(); shrine.Clear(); tutorial.Clear();
            memory.NextLife();

            Sim = anchors[Mathf.Clamp(anchor, 0, anchors.Count - 1)].Copy();
            Sim.KeepHero(level, xp, life);
            field.Sim = Sim;
            run.Life = life; run.HeroLevel = level; run.HeroXp = xp;
            time = 0; wonFor = 0; events.Clear();
            units.Clear(); buildings.Clear();
            Look(true);
            field.Mood?.SetNodes(Sim.Nodes);
            FindHome();
            field.S.Rig.Blink(homeAt, homeYaw, homeLevel);
        }

        /// The people, houses and the land stay for the last scene. Hands, menus and marks go.
        public void Exit()
        {
            if (field == null || aftermath != null) return;
            menu.Close();
            left.PutBack(); right.PutBack(); right.ClearSelection(false);
            tutorial.Clear(); shrine.Clear(); tool.Cancel(); people.Clear(); menu.Destroy(); board.Silence();
            field.Marks.Clear(); field.Air.Clear(); field.Marks.Send(); field.Air.Send();
            if (field.AtRig != null) Things.Remove(field.AtRig.gameObject);
            field.S.Audio.SetLoop("amb.river", false);
            if (Sim.Result == MatchResult.Won) { aftermath = Aftermath.On(field); aftermath.Halt = () => Paused; }
        }

        /// Takes everything away. Enter calls it too, so a second mission starts clean.
        public void Clear()
        {
            anchors.Clear(); anchorNumbers.Clear();
            foreach (Texture2D t in anchorPictures) if (t != null) Things.Remove(t);
            anchorPictures.Clear();
            time = wonFor = 0; both = null; EnemiesBeaten = UnitsLost = 0;
            if (field == null) return;
            if (aftermath == null) board.Silence();
            aftermath = null; quiet = false;
            tutorial.Clear(); memory.Destroy(); menu.Destroy();
            field.Marks.Destroy(); field.Air.Destroy();
            if (field.AtRig != null) Things.Remove(field.AtRig.gameObject);
            if (field.Root != null) Things.Remove(field.Root.gameObject);
            field = null; Sim = null;
        }
    }
}
