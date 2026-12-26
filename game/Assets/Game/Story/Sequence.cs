using System;
using System.Collections;
using System.Collections.Generic;

namespace CM.Story
{
    /// Runs a scene that is written as one method. The method can yield:
    ///   a number      wait so many seconds        a Func<bool>  wait until it is true
    ///   null          go on in the next frame     an IEnumerator  run it to its end first
    /// It uses only the time given to Tick, so tests can run a scene as fast as they like.
    internal sealed class Sequence
    {
        readonly Stack<IEnumerator> running = new Stack<IEnumerator>();
        Func<bool> until;
        float wait;

        public Sequence(IEnumerator script) { running.Push(script); }

        public bool Finished => running.Count == 0;

        public void Tick(float deltaTime)
        {
            float left = deltaTime;
            for (int guard = 0; guard < 10000 && running.Count > 0; guard++)
            {
                if (until != null)
                {
                    if (!until()) return;
                    until = null;
                }
                if (wait > 0)
                {
                    if (wait > left) { wait -= left; return; }
                    left -= wait;
                    wait = 0;
                }
                IEnumerator top = running.Peek();
                if (!top.MoveNext()) { running.Pop(); continue; }
                switch (top.Current)
                {
                    case null: return;
                    case float seconds: wait = seconds; break;
                    case int seconds: wait = seconds; break;
                    case Func<bool> condition: until = condition; break;
                    case IEnumerator inner: running.Push(inner); break;
                    default: throw new InvalidOperationException("A scene cannot yield " + top.Current.GetType().Name);
                }
            }
        }
    }
}
