// Keeps the save of the player in the background: the war never waits for the disk. The newest save wins, older ones that wait are left out.
using System;
using System.Threading;
using System.Threading.Tasks;
using CM.Contracts;
using UnityEngine;

namespace CM.App
{
    public sealed class SaveKeeper
    {
        readonly ISaveStore store;
        readonly object gate = new object();
        SaveGame waiting;
        Action before;
        Task running;
        bool lastOk = true;

        /// active false = automatic runs: nothing is read and nothing is kept.
        public SaveKeeper(ISaveStore store, bool active) { this.store = store; Active = active; }

        public bool Active { get; }
        /// How many saves were written, for tests and numbers.
        public int Written { get; private set; }
        /// Milliseconds of the last writing, in the background.
        public float Milliseconds { get; private set; }

        /// The save must not be changed by anybody after this call. finish = the rest of its making, done in the background.
        public void Write(SaveGame save, Action finish = null)
        {
            if (!Active) return;
            lock (gate)
            {
                waiting = save; before = finish;
                if (running == null) running = Task.Run((Action)Work);
            }
        }

        /// Writes and waits for it. False = it did not work.
        public bool WriteNow(SaveGame save, Action finish = null)
        {
            if (!Active) return false;
            Write(save, finish);
            return Flush() && lastOk;
        }

        /// Waits until everything is on the disk, but never for ever: a dead disk must not keep the program open.
        public bool Flush(int limit = 10000)
        {
            Task t;
            lock (gate) t = running;
            return t == null || t.Wait(limit);
        }

        public SaveGame Read(out SaveState state)
        {
            state = SaveState.None;
            if (!Active) return null;
            Flush();
            return store.Read(out state);
        }

        void Work()
        {
            while (true)
            {
                SaveGame next; Action finish;
                lock (gate)
                {
                    next = waiting; finish = before; waiting = null; before = null;
                    if (next == null) { running = null; return; }
                }
                var watch = System.Diagnostics.Stopwatch.StartNew();
                try { finish?.Invoke(); lastOk = store.Write(next); }
                catch (Exception e) { lastOk = false; Debug.LogWarning("CM SAVE could not be written: " + e.Message); }
                Milliseconds = (float)watch.Elapsed.TotalMilliseconds;
                if (lastOk) Written++;
            }
        }
    }
}