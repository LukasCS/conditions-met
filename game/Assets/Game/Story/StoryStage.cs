using System;
using System.Collections;
using System.Collections.Generic;
using CM.Contracts;
using UnityEngine;

namespace CM.Story
{
    /// One scene of the story. Script() is the scene from top to bottom. Everything runs on the time given to Tick.
    internal abstract class StoryStage : IStage
    {
        public const float MoreLightAfter = 25, GoesOnAfter = 45;

        readonly List<Sequence> beside = new List<Sequence>();
        Sequence main;
        bool skipReady, finished;

        protected StoryStage(string id, Shared shared) { Id = id; Shared = shared; }

        public string Id { get; }
        public bool Done => finished;
        protected Shared Shared { get; }
        protected Services S { get; private set; }
        protected Transform Root { get; private set; }
        protected Toucher Hands { get; private set; }
        internal System.Collections.Generic.IReadOnlyList<Touchable> Targets => Hands == null ? System.Array.Empty<Touchable>() : Hands.Things;
        protected float Dt { get; private set; }
        protected float Age { get; private set; }

        /// Makes the world of this scene complete, whatever was before it (normal play, a skipped scene, the developer key).
        protected abstract void Prepare();
        protected abstract IEnumerator Script();
        protected virtual void Frame() { }
        protected virtual void Leave() { }
        /// Called when the player skips. Return true if the scene is over with that, false if it must go on (a choice).
        protected virtual bool Skipped() => true;

        public void Enter(Services services)
        {
            S = services;
            finished = false; skipReady = false; Age = 0;
            beside.Clear();
            Root = new GameObject("Story " + Id).transform;
            Hands = new Toucher(services, Root);
            StoryStages.Active = this;
            Prepare();
            main = new Sequence(Script());
        }

        public void Tick(float deltaTime)
        {
            if (Root == null || finished) return;
            Dt = deltaTime; Age += deltaTime;
            Hands.Tick(deltaTime);
            Shared.Tick(S, deltaTime);
            for (int i = beside.Count - 1; i >= 0; i--)
            {
                beside[i].Tick(deltaTime);
                if (i < beside.Count && beside[i].Finished) beside.RemoveAt(i);
            }
            if (main != null)
            {
                main.Tick(deltaTime);
                if (main.Finished) finished = true;
            }
            Frame();
            Shared.Draw(S);
            CheckSkip();
        }

        public void Exit()
        {
            Leave();
            if (Root != null) Look.Kill(Root.gameObject);
            Root = null; main = null; beside.Clear();
            if (StoryStages.Active == this) StoryStages.Active = null;
        }

        /// SkipHeld comes true when the player has held the button for 1.5 s (CM.Player counts the time).
        void CheckSkip()
        {
            if (!S.Hands.SkipHeld) { skipReady = true; return; }
            if (!skipReady || !CanSkip || !S.Settings.StorySeen) return;      // still held from the scene before
            skipReady = false;
            S.Captions?.Clear();
            if (Skipped()) finished = true;
        }

        /// S0 and the choices cannot be skipped.
        protected virtual bool CanSkip => true;

        // ---------------------------------------------------------------- words for the scripts

        /// Runs something at the same time.
        protected void Beside(IEnumerator script) => beside.Add(new Sequence(script));
        protected void StopBeside() => beside.Clear();
        /// Replaces the rest of the scene, for a skip inside a scene.
        protected void GoTo(IEnumerator script) { beside.Clear(); main = new Sequence(script); }

        /// Speaks a line and waits until it is over.
        protected IEnumerator Say(string line, float pause = 0)
        {
            yield return S.Audio.Say(line);
            if (pause > 0) yield return pause;
        }

        protected IEnumerator Over(float seconds, Action<float> set)
        {
            for (float t = 0; t < seconds; t += Dt) { set(t / seconds); yield return null; }
            set(1);
        }

        /// Waits for the player. The hint gets brighter after 25 s, and after 45 s the story goes on by itself (0 = it waits for ever).
        protected IEnumerator WaitFor(Func<bool> done, Touchable hint = null, float hintFrom = 0.45f, float goesOn = GoesOnAfter)
        {
            for (float t = 0; !done(); t += Dt)
            {
                if (goesOn > 0 && t >= goesOn) break;
                if (hint != null) hint.Hint = t < MoreLightAfter ? hintFrom : Mathf.Lerp(hintFrom, 1, (t - MoreLightAfter) / 3);
                yield return null;
            }
            if (hint != null) hint.Hint = 0;
        }

        /// In front of the eyes at eye height, in real metres, level.
        protected Vector3 Ahead(float metres, float up = 0) =>
            S.Rig.Head.position + (Look.Flat(S.Rig.Head.forward) * metres + Vector3.up * up) * S.Rig.Scale;

        protected IHand MainHand => S.Settings.LeftHanded ? S.Hands.Left : S.Hands.Right;
        protected IHand Hand(Side side) => side == Side.Left ? S.Hands.Left : S.Hands.Right;

        /// The fingers belong to the player again (S5 opens them until the end of S6).
        internal static void ReleaseHands()
        {
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                HandView view = HandView.Of(side);
                if (view != null) view.Change = null;
            }
        }

        protected static void HideHeroHands(bool hidden)
        {
            foreach (Side side in new[] { Side.Left, Side.Right })
            {
                HandView view = HandView.Of(side);
                if (view != null) view.Hidden = hidden;
            }
        }
    }
}
