// Plays the story with the fake hands of CM.Tests.Shared, much faster than real time.
using System;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using CM.Story;
using UnityEngine;

namespace CM.Tests.StoryTests
{
    internal sealed class StoryBot
    {
        public const float Dt = 1 / 30f;
        public readonly Services S;
        public readonly FakeHands Hands;
        public readonly FakeRig Rig;
        public readonly FakeAudio Audio;
        public Action AfterTick;
        public IStage Stage;
        public float Age;

        public StoryBot(Services services = null, FakeHands hands = null)
        {
            S = services ?? Fakes.Make();
            Hands = hands ?? (FakeHands)S.Hands; Rig = (FakeRig)S.Rig; Audio = (FakeAudio)S.Audio;
            Rest();
        }

        public FakeHand Right => Hands.RightHand;

        /// Hands down beside the body, pointing at the floor behind him, so that nothing is touched by chance.
        public void Rest()
        {
            foreach (var h in new[] { Hands.LeftHand, Hands.RightHand })
            {
                h.PinchHeld = h.GripHeld = false;
                Vector3 p = Rig.Head.position + (Rig.Root.right * (h.Side == Side.Left ? -0.35f : 0.35f) + Vector3.down * 0.75f) * Rig.Scale;
                h.Palm = new Pose(p, Quaternion.LookRotation(Vector3.down, Rig.Root.forward));
                h.PinchPoint = p;
                h.Aim = new Ray(p, Vector3.down + Vector3.back * 0.001f);
            }
        }

        public void Enter(IStage stage) { Stage = stage; Age = 0; stage.Enter(S); Rest(); }

        public void Tick() { Stage.Tick(Dt); Age += Dt; AfterTick?.Invoke(); }

        public void Run(float seconds) { for (float t = 0; t < seconds && !Stage.Done; t += Dt) Tick(); }

        /// Returns the seconds it took, or -1 when it did not happen in time.
        public float Until(Func<bool> what, float limit)
        {
            for (float t = 0; t < limit; t += Dt) { if (what()) return t; Tick(); }
            return what() ? limit : -1;
        }

        public void HandTo(Vector3 p)
        {
            Right.PinchPoint = p;
            Right.Palm = new Pose(p, Rig.Head.rotation);
            Right.Aim = new Ray(Rig.Head.position, (p - Rig.Head.position).normalized);
        }

        /// Waits for a target, puts the hand on it, pinches for a time and opens.
        public bool Take(string id, float hold = 0.2f, float wait = 60)
        {
            Vector3 p = default;
            if (Until(() => StoryStages.TryGetTarget(id, out p), wait) < 0) return false;
            HandTo(p); Tick();
            Right.PinchHeld = true;
            for (float t = 0; t < hold; t += Dt) Tick();
            Right.PinchHeld = false; Tick();
            Rest(); Tick();
            return true;
        }

        /// One click with the mouse of the PC. Waits until the scene has taken it.
        public bool Click()
        {
            int Clicks() { int n = 0; foreach (string x in Audio.Played) if (x == "room.click") n++; return n; }
            int was = Clicks();
            return Take("room.mouse") && Until(() => Clicks() > was, 4) >= 0;
        }

        /// Only the ray, from far away.
        public bool Point(string id, float hold = 0.2f, float wait = 60)
        {
            Vector3 p = default;
            if (Until(() => StoryStages.TryGetTarget(id, out p), wait) < 0) return false;
            Right.Aim = new Ray(Right.PinchPoint, (p - Right.PinchPoint).normalized);
            Tick();
            Right.PinchHeld = true;
            for (float t = 0; t < hold; t += Dt) Tick();
            Right.PinchHeld = false; Tick();
            Rest(); Tick();
            return true;
        }

        public void DrawLine(Vector2 from, Vector2 to)
        {
            for (int i = 0; i <= 20; i++)
            {
                Vector2 q = Vector2.Lerp(from, to, i / 20f);
                Vector3 p = S.World.ToWorld(new V2(q.x, q.y));
                Right.Aim = new Ray(Rig.Head.position, (p - Rig.Head.position).normalized);
                Right.PinchHeld = i > 0;
                Tick();
            }
            Right.PinchHeld = false; Tick();
            Rest(); Tick();
        }

        /// Does everything a player does in this scene. False = it did not end.
        public bool Play(IStage stage, int gift = 1, string choice = null)
        {
            Enter(stage);
            switch (stage.Id)
            {
                case StageIds.Fitting: Take("fitting.door"); break;
                case StageIds.Room: Take("room.photo", 1); Take("room.letter", 1); Take("room.desk", 1); break;
                case StageIds.TenYears: for (int i = 0; i < 6; i++) Click(); break;
                case StageIds.Update: Take("room.play"); break;
                case StageIds.Drink: Take("room.fridge"); Take("room.handle"); Take("room.can", 0.5f); break;
                case StageIds.Goddess:
                    Until(() => Audio.Said.Contains("g.level"), 60);
                    Run(6);
                    DrawLine(new Vector2(36, 110), new Vector2(46, 118));
                    break;
                case StageIds.Gifts: Take("gift." + gift, 1.7f); break;
                case StageIds.Race: Take("race." + (choice ?? "hearthfolk"), 1.2f); break;
                case StageIds.AboveTheWorld: Take("above.village"); break;
                case StageIds.End: Take("end.rest"); break;
                case StageIds.Title: Take("title." + choice, choice == "begin" ? 1.7f : 0.6f); break;
                case StageIds.Missions: if (choice != "back") { Take("campaign." + choice.Split('.')[0], 0.9f); Take("mission." + choice, 0.9f); } else Take("mission.back", 0.5f); break;
                case StageIds.Between: Take("between." + choice, 0.6f); break;
                case StoryStages.Won: Take("won.on", 0.6f); break;
            }
            return Until(() => stage.Done, 90) >= 0;
        }

        public void Close()
        {
            StoryStages.Clear(S);
            UnityEngine.Object.DestroyImmediate(Rig.Root.gameObject);
        }
    }
}
