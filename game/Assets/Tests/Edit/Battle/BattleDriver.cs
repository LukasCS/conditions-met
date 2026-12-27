// Plays the battle in edit mode with fake hands: one call = one or more frames.
using System;
using System.Collections.Generic;
using System.Linq;
using CM.Battle;
using CM.Contracts;
using CM.Core;
using UnityEngine;

namespace CM.Tests.BattleTests
{
    internal sealed class BattleDriver : IDisposable
    {
        public const float Frame = 1f / 60;
        public readonly Services S;
        public readonly BattleStage Stage;
        public readonly FakeHands Hands;
        public readonly Queue<Command> Seen = new Queue<Command>();
        Command last;

        public BattleDriver(GiftKind gift = GiftKind.None, Services services = null, int life = 1, string mission = null)
        {
            S = services ?? Fakes.Make();
            if (mission != null) { S.Run.MissionId = mission; S.Run.Race = MissionBook.Of(mission).Race; }
            S.Run.Gift = gift; S.Run.Life = life;
            Hands = (FakeHands)S.Hands;
            // Both hands lie still in front of the player and point to the sky.
            Stage = new BattleStage(SimFactory.Create) { MakePictures = services != null };
            Stage.Enter(S);
            Rest(Hands.LeftHand, -0.25f); Rest(Hands.RightHand, 0.25f);
        }

        public ISim Sim => Stage.Sim;
        public FakeHand Right => Hands.RightHand;
        public FakeHand Left => Hands.LeftHand;
        public FakeAudio Audio => (FakeAudio)S.Audio;
        public Vector3 Eyes => S.Rig.Head.position;

        public void Rest(FakeHand h, float side)
        {
            h.Palm = new Pose(Eyes + new Vector3(side, -0.2f, 0.4f) * S.Rig.Scale, Quaternion.identity);
            h.PinchPoint = h.Palm.position + Vector3.forward * 0.1f * S.Rig.Scale;
            h.Aim = new Ray(Eyes, new Vector3(side, 0.5f, 1).normalized);
        }

        public void Frames(int n = 1)
        {
            for (int i = 0; i < n; i++)
            {
                Stage.Tick(Frame);
                if (Stage.LastCommand != null && Stage.LastCommand != last) { last = Stage.LastCommand; Seen.Enqueue(last); }
                foreach (FakeHand h in new[] { Left, Right }) { h.PinchDown = h.PinchUp = false; }
                Hands.Wind = null; Hands.Meteor = null; Hands.ClearSelectionDown = false;
                Hands.Stamp = Hands.Pull = Hands.Throw = null; Hands.MenuDown = false;
            }
        }

        public void Seconds(float s) => Frames(Mathf.CeilToInt(s / Frame));

        public void Point(FakeHand h, Vector3 at)
        {
            h.Aim = new Ray(Eyes, (at - Eyes).normalized);
            h.Palm = new Pose(h.Aim.GetPoint(0.6f * S.Rig.Scale), Quaternion.LookRotation(h.Aim.direction));
            h.PinchPoint = h.Palm.position;
        }

        public Vector3 World(V2 p) => S.World.ToWorld(p);
        public void Point(FakeHand h, V2 at) => Point(h, World(at));
        public void Down(FakeHand h) { h.PinchHeld = true; h.PinchDown = true; }
        public void Up(FakeHand h) { h.PinchHeld = false; h.PinchUp = true; }

        public UnitState First(UnitKind kind) => Sim.Units.First(u => u.Kind == kind);
        public UnitState Unit(int id) => Sim.Units.FirstOrDefault(u => u.Id == id);
        public NodeState NearestTree(V2 p) => Sim.Nodes.Where(n => n.Kind == ResourceKind.Wood && n.Amount > 0).OrderBy(n => (n.Pos - p).Length).First();
        public V2 Hall => Sim.Heart;
        public Command[] All(CommandType type) => Seen.Where(c => c.Type == type).ToArray();

        /// Open ground without trees and houses, at least this far from the Hall.
        public V2 Open(float from, float room = 5)
        {
            for (float r = from; r < 110; r += 2)
            for (float a = 0; a < 6.28f; a += 0.25f)
            {
                var p = new V2(Hall.X + Mathf.Cos(a) * r, Hall.Z + Mathf.Sin(a) * r);
                if (IsOpen(p, room)) return p;
            }
            throw new Exception("no open ground");
        }
        public bool IsOpen(V2 p, float room)
        {
            if (p.X < 8 || p.Z < 8 || p.X > 248 || p.Z > 248) return false;
            for (float a = 0; a < 6.28f; a += 0.7f) if (!Sim.Map.Walkable(new V2(p.X + Mathf.Cos(a) * room, p.Z + Mathf.Sin(a) * room))) return false;
            return Sim.Map.Walkable(p) && !Sim.Nodes.Any(n => n.Amount > 0 && (n.Pos - p).Length < room) && !Sim.Buildings.Any(b => (b.Pos - p).Length < room + Rules.Of(b.Kind).Size * 0.75f) && !Sim.Units.Any(u => (u.Pos - p).Length < room);
        }
        public void Pinch(FakeHand h, Item item) { h.Aim = new Ray(Eyes, (item.At - Eyes).normalized); h.PinchPoint = item.At; Frames(2); Down(h); Frames(1); }
        public string Note(Side side) => Stage.Field.Notes[(int)side].Text;

        /// Free, level grass near the Hall for this building.
        public V2 FreePlace(BuildingKind kind)
        {
            for (float r = 12; r < 60; r += 2)
            for (float a = 0; a < 6.28f; a += 0.3f)
            {
                V2 p = Rules.Snap(kind, new V2(Hall.X + Mathf.Cos(a) * r, Hall.Z + Mathf.Sin(a) * r));
                if (Sim.Map.CanPlace(kind, p, 0)) return p;
            }
            throw new Exception("no free place for " + kind);
        }

        /// Selects by a sweep over these places.
        public void Sweep(params V2[] over)
        {
            Hands.Sweep = true;
            foreach (V2 p in over) { Point(Right, p); Frames(2); }
            Hands.Sweep = false;
            Frames(1);
        }

        /// Draws with the right hand through these points, in small moves.
        public void Draw(params V2[] points)
        {
            Point(Right, points[0]); Frames(1);
            Down(Right); Frames(1);
            for (int i = 1; i < points.Length; i++)
            {
                V2 d = points[i] - points[i - 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(d.Length / 1.5f));
                for (int k = 1; k <= n; k++) { Point(Right, points[i - 1] + d * (k / (float)n)); Frames(1); }
            }
            Up(Right); Frames(1);
        }

        public void Dispose()
        {
            Stage.Clear();
            if (S.Rig.Root != null) UnityEngine.Object.DestroyImmediate(S.Rig.Root.gameObject);
        }
    }
}
