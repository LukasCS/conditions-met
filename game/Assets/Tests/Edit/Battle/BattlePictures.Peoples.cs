// Pictures of what the four peoples do with the hands, of their villages, of the menu and of what a mission says.
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using NUnit.Framework;
using UnityEngine;

namespace CM.Tests.BattleTests
{
    public partial class BattlePictures
    {
        void Village(params BuildingKind[] kinds)
        {
            SimDev.AddResources(d.Sim, 2000);
            foreach (BuildingKind k in kinds) SimDev.Build(d.Sim, k, Team.Player, d.FreePlace(k));
            d.Frames(3);
        }

        void Stand(V2 at, params UnitKind[] kinds) { for (int i = 0; i < kinds.Length; i++) SimDev.Spawn(d.Sim, kinds[i], Team.Player, new V2(at.X + i % 4 * 3, at.Z + i / 4 * 3.2f)); d.Frames(3); }

        /// A real hand of the hero at this place before his eyes (right, up, forward in real metres).
        GhostHand Own(FakeHand h, Vector3 at, System.Action<GhostHand, Vector3> shape)
        {
            Transform head = d.S.Rig.Head;
            h.Source = HandSourceKind.TrackedHand;
            Vector3 p = head.position + head.rotation * at * d.S.Rig.Scale;
            GhostHand own = Shown(h, g => shape(g, p));
            h.Palm = own.Palm; h.PinchPoint = own.PinchPoint; h.Aim = new Ray(own.Palm.position, (own.Palm.position - d.Eyes).normalized);
            return own;
        }

        V2 Under(FakeHand h) => d.S.World.ToSim(d.S.World.RayToGround(new Ray(d.Eyes, (h.Palm.position - d.Eyes).normalized), out Vector3 p) ? p : h.Palm.position);

        [Test]
        public void LiraenPictures()
        {
            Begin(GiftKind.None, "liraen.1"); d.Stage.Board.Clear();
            Village(Peoples.BuiltBy(Race.Liraen).Where(k => Rules.Of(k).Age <= 3 && !Facts.Is(k, BuildingRole.Wall) && !Facts.Is(k, BuildingRole.Gate)).ToArray());
            Stand(d.Open(18, 6), UnitKind.WalkingTree, UnitKind.StagRider, UnitKind.WalkingTree);
            Look(d.Hall, 34); d.Seconds(1);
            Shot("50-liraen-village");
            GhostHand own = Own(d.Right, new Vector3(0.09f, -0.09f, 0.5f), (g, p) => g.PalmAt(p, Quaternion.LookRotation(d.S.Rig.Head.forward, d.S.Rig.Head.up), 0.5f, 0.3f));
            V2 at = d.Open(20, 5);
            for (int i = 0; i < 3; i++) { d.Hands.Seed = d.World(new V2(at.X + i * 4, at.Z)); d.Seconds(0.4f); }
            Look(new V2(at.X + 4, at.Z), 24); own.PalmAt(d.World(new V2(at.X + 8, at.Z)) + Vector3.up * 6, Quaternion.LookRotation(Vector3.forward, Vector3.up), 0.5f, 0.3f); d.Right.Palm = own.Palm;
            d.Hands.Seed = d.World(new V2(at.X + 9, at.Z)); d.Seconds(0.3f);
            Shot("51-seeds");
            d.Hands.Seed = null; own.Tracked = false; d.Frames(5);
            NodeState tree = d.NearestTree(new V2(d.Hall.X + 14, d.Hall.Z - 12));
            Look(tree.Pos, 22); d.Hands.Pull = d.World(tree.Pos); d.Frames(1); d.Seconds(0.45f);
            Shot("52-tree-wakes");
            d.Seconds(4); Shot("53-tree-walks");
            Look(d.Hall, 36); d.Hands.Pull = d.World(d.Hall); d.Frames(2); d.Point(d.Right, d.Open(26, 8)); d.Frames(10);
            Shot("54-heart-tree-way");
            d.Down(d.Right); d.Frames(2); d.Up(d.Right); d.Frames(2); d.Rest(d.Right, 0.25f); d.Stage.Speed = 4; d.Seconds(3); d.Stage.Speed = 1; d.Seconds(0.3f);
            Look(d.Hall, 30); d.Frames(3); Shot("55-heart-tree-walks");
        }

        [Test]
        public void DorrimPictures()
        {
            Begin(GiftKind.None, "dorrim.1"); d.Stage.Board.Clear(); d.Sim.Player.Age = 3;
            Village(Peoples.BuiltBy(Race.Dorrim).Where(k => Rules.Of(k).Age <= 3 && !Facts.Is(k, BuildingRole.Wall)).ToArray());
            Stand(d.Open(16, 6), UnitKind.Axeguard, UnitKind.Pikeguard, UnitKind.Axeguard, UnitKind.Miner);
            Look(d.Hall, 34); d.Seconds(1);
            Shot("56-dorrim-village");
            d.Hands.BuildPalmOpen = true;
            var up = Quaternion.LookRotation(new Vector3(0.45f, 0.1f, 1), Vector3.down);
            GhostHand own = Own(d.Left, new Vector3(-0.02f, -0.12f, 0.46f), (g, p) => g.PalmAt(p, up, 0, 0.7f));
            d.Left.Palm = new Pose(d.Left.Palm.position, up); d.Seconds(0.6f);
            Item tower = d.Stage.Palm.ItemOf("Burrow");
            d.Right.Aim = new Ray(d.Eyes, (tower.At - d.Eyes).normalized); d.Frames(20);
            Shot("57-dorrim-palm");
            d.Pinch(d.Right, tower); d.Up(d.Right); d.Frames(1); d.Hands.BuildPalmOpen = false; d.Rest(d.Right, 0.25f); d.Seconds(8);
            Shot("58-made-in-the-hand");
            d.Stage.Speed = 8; for (int i = 0; i < 1200 && d.Sim.Player.PrepareProgress < 1; i++) d.Frames(1); d.Stage.Speed = 1;
            own.Tracked = false;
            V2 place = d.FreePlace(BuildingKind.Burrow);
            Look(place, 26);
            own = Own(d.Right, Vector3.forward, (g, p) => g.PalmAt(d.World(place) + Vector3.up * 11, Quaternion.LookRotation(Vector3.forward, Vector3.up), 1, 0)); d.Seconds(2.5f);
            Shot("59-stamp-ready");
            own.PalmAt(d.World(place) + Vector3.up * 5, Quaternion.LookRotation(Vector3.forward, Vector3.up), 1, 0); d.Right.Palm = own.Palm;
            d.Hands.Stamp = d.World(place); d.Frames(10);
            Shot("60-stamped");
            own.Tracked = false; d.Rest(d.Right, 0.25f);
            V2 a = d.Open(18, 3), b = new V2(a.X + 24, a.Z + 8);
            for (float t = 0; t < 6.28f && !d.IsOpen(b, 3); t += 0.2f) b = new V2(a.X + Mathf.Cos(t) * 26, a.Z + Mathf.Sin(t) * 26);
            Look((a + b) * 0.5f, 28);
            for (int i = 0; i <= 20; i++) { d.Hands.Finger = d.World(a + (b - a) * (i / 20f)); d.Frames(1); }
            Shot("61-finger-draws");
            d.Hands.Finger = null; d.Frames(12); d.Seconds(3.5f); Shot("62-digging");
            d.Stage.Speed = 8; d.Seconds(8); d.Stage.Speed = 1; d.Seconds(1); Shot("63-tunnel");
            d.Stage.Tool.Begin(LandTool.What.Wall, Side.Right, BuildingKind.StoneWall);
            a = d.Open(24, 6); Look(a, 26);
            d.Point(d.Right, new V2(a.X - 7, a.Z)); d.Down(d.Right); d.Frames(2); d.Up(d.Right); d.Frames(2); d.Point(d.Right, new V2(a.X + 7, a.Z + 1)); d.Frames(4);
            Shot("64-wall-line");
            d.Down(d.Right); d.Frames(2); d.Up(d.Right); d.Frames(6); d.Stage.Tool.Cancel(); d.Rest(d.Right, 0.25f); d.Seconds(9);
            Shot("65-wall");
        }

        [Test]
        public void GorrakPictures()
        {
            Begin(GiftKind.None, "gorrak.1"); d.Stage.Board.Clear();
            Village(Peoples.BuiltBy(Race.Gorrak).Where(k => Rules.Of(k).Age <= 2 && !Facts.Is(k, BuildingRole.Wall)).ToArray());
            V2 at = d.Open(18, 7);
            Stand(at, UnitKind.GorrakWarrior, UnitKind.GorrakWarrior, UnitKind.GorrakWarrior, UnitKind.Skrit, UnitKind.Slinger, UnitKind.FangRider, UnitKind.GorrakWarrior, UnitKind.Troll);
            Look(d.Hall, 34); d.Seconds(1);
            Shot("66-gorrak-village");
            d.Stage.Panel.Open(d.Stage.Field.Buildings.FindRole(BuildingRole.Hall, Team.Player), Side.Right); d.Seconds(0.6f);
            d.Point(d.Right, d.Stage.Panel.ItemOf("All together").At); d.Frames(15);
            Shot("67-gorrak-panel");
            V2 to = d.Open(30, 8);
            d.Pinch(d.Right, d.Stage.Panel.ItemOf("All together")); d.Point(d.Right, to); d.Frames(3); Shot("68-tribe-way"); d.Up(d.Right); d.Frames(3); d.Rest(d.Right, 0.25f);
            d.Stage.Speed = 4; d.Seconds(2.5f); d.Stage.Speed = 1; Look(d.Hall, 34); d.Seconds(0.5f);
            Shot("69-tribe-walks");
            Look(new V2(at.X + 8, at.Z), 28);
            foreach (UnitState u in d.Sim.Units.Where(u => u.Team == Team.Player && u.Kind == UnitKind.GorrakWarrior)) { d.Stage.Field.Units.Find(u.Id).Selected = true; d.Stage.Field.Selected.Add(u.Id); }
            UnitState w = d.Sim.Units.Where(u => u.Kind == UnitKind.GorrakWarrior && u.Team == Team.Player).OrderBy(u => (u.Pos - at).Length).First();
            d.Point(d.Right, d.World(w.Pos) + Vector3.up); d.Frames(1); d.Down(d.Right); d.Frames(12);
            d.Right.PalmSpeedReal = new Vector3(2.2f, 0.4f, 0.5f); d.Frames(3); Shot("70-throw-aim");
            d.Hands.Throw = new Vector3(2.2f, 0.4f, 0.5f); d.Frames(1); d.Up(d.Right); d.Right.PalmSpeedReal = Vector3.zero; d.Rest(d.Right, 0.25f); d.Seconds(0.75f);
            Shot("71-they-fly");
            d.Seconds(0.8f); Shot("72-they-land");
        }

        [Test]
        public void HearthfolkPictures()
        {
            Begin(GiftKind.None, "hearth.1"); d.Sim.Player.Age = 4;
            Village(BuildingKind.Market, BuildingKind.SiegeWorkshop, BuildingKind.Everbanner, BuildingKind.Gate, BuildingKind.House);
            V2 at = d.Open(18, 7);
            Stand(at, UnitKind.Knight, UnitKind.Swordsman, UnitKind.Swordsman, UnitKind.Archer, UnitKind.TradeCart, UnitKind.Spearman);
            Look(at, 28); d.Hands.Banner = d.World(at);
            Own(d.Right, new Vector3(0.16f, 0.02f, 0.5f), (g, p) => g.PalmAt(p, Quaternion.LookRotation(d.S.Rig.Head.right * -1 + d.S.Rig.Head.forward * 0.4f, d.S.Rig.Head.right), 1, 0));
            d.Seconds(1); Shot("73-banner-in-the-hand");
            foreach (HandView v in Resources.FindObjectsOfTypeAll<HandView>()) if (v != null) Object.DestroyImmediate(v.gameObject);
            d.Hands.Banner = null; d.Right.Source = HandSourceKind.Script; d.Rest(d.Right, 0.25f); d.Frames(3); d.Stage.People.PlantBanner(at, Side.Right); d.Seconds(1);
            Shot("74-banner-planted");
            Look(d.Hall, 40); d.Seconds(0.5f); Shot("75-hearth-late-village");
        }

        [Test]
        public void MenuPictures()
        {
            Begin(GiftKind.None, "liraen.1"); d.S.Rig.Head.localRotation = Quaternion.Euler(20, 0, 0); d.Stage.Board.Clear(); d.Stage.Board.Begin(); d.Seconds(1.5f);
            Shot("76-mission-words");
            d.Seconds(7.5f); Shot("77-goals");
            Look(d.Hall, 34); d.S.Rig.Head.localRotation = Quaternion.Euler(8, 0, 0); d.Frames(3);
            d.Hands.MenuDown = true; d.Frames(12);
            d.Stage.Menu.Find("Save", out Vector3 at); d.Point(d.Right, at); d.Right.PinchPoint = d.Eyes; d.Frames(12); Shot("78-menu");
            d.Stage.Menu.Find("Leave", out at); d.Point(d.Right, at); d.Right.PinchPoint = d.Eyes; d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(12); Shot("79-menu-leave");
            d.Stage.Menu.Find("Settings", out at); d.Point(d.Right, at); d.Right.PinchPoint = d.Eyes; d.Down(d.Right); d.Frames(1); d.Up(d.Right); d.Frames(3);
            d.Stage.Menu.Find("Music", out at, 0.06f); d.Point(d.Right, at); d.Right.PinchPoint = d.Eyes; d.Frames(12); Shot("80-settings");
        }

        [Test]
        public void SignPictures()
        {
            Begin(GiftKind.None, "hearth.2"); d.Stage.Board.Clear();
            Look(d.Hall, 34); V2 at = new V2(d.Hall.X + 6, d.Hall.Z + 14);
            void Sign(int number, V2 p, float value) => d.Stage.Board.MissionSign(new SimEvent { Type = SimEventType.MissionSign, A = number, Pos = p, Value = value });
            Sign(MissionSigns.GoalPlace, new V2(at.X - 18, at.Z), 9); Sign(MissionSigns.Slide, at, 4); d.Seconds(2);
            Shot("81-pass-signs");
            Sign(MissionSigns.Slide, at, 0); d.Seconds(0.35f); Shot("82-slide");
            for (int i = 0; i < 3; i++) { Sign(MissionSigns.GlassLine, new V2(at.X, at.Z - 8), 0); d.Seconds(0.8f); }
            Sign(MissionSigns.Danger, new V2(at.X + 16, at.Z + 10), 6); d.Seconds(0.5f); Shot("83-glass-line");
        }
    }
}
