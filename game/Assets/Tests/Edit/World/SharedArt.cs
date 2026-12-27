using System;
using System.Reflection;
using System.Threading.Tasks;
using CM.Contracts;
using UnityEngine.Profiling;

namespace CM.Tests.WorldTests
{
    /// One store of models for all tests of the land, as in the game, which makes one at its start. A new store builds every model of the game
    /// on eight threads and keeps several hundred megabytes: a land that is built beside it seems slow and seems to leave memory behind.
    internal static class SharedArt
    {
        static IArt art;

        /// Null when CM.Art is not there. The test assembly has no reference to it on purpose: World may not need it.
        public static IArt Get()
        {
            if (art != null) return art;
            var factory = Type.GetType("CM.Art.ArtFactory, CM.Art"); if (factory == null) return null;
            art = (IArt)factory.GetMethod("Create").Invoke(null, null);
            if (art.GetType().GetField("Warm", BindingFlags.Instance | BindingFlags.Public)?.GetValue(art) is Task warm) warm.Wait(120000);
            return art;
        }
    }

    /// Counts pieces of managed memory that a call makes on this thread. GC.GetAllocatedBytesForCurrentThread is not used: it has to be proven first
    /// that a counter counts, so Count checks itself with one known array.
    internal static class Garbage
    {
        static object keep;

        public static int Count(Action work)
        {
            if (Raw(() => keep = new byte[1000]) < 1) throw new InvalidOperationException("the counter of garbage does not count");
            return Raw(work);
        }

        static int Raw(Action work)
        {
            var recorder = Recorder.Get("GC.Alloc"); recorder.enabled = false; recorder.FilterToCurrentThread(); recorder.enabled = true;
            try { work(); } finally { recorder.enabled = false; recorder.CollectFromAllThreads(); }
            return recorder.sampleBlockCount;
        }
    }
}