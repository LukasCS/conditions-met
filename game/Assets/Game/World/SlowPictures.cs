// A probe for single slow pictures. It is off and costs nothing until the environment variable CM_SLOW is set. It compares the time on the
// clock with the processor cycles that the main thread really used: a picture that is long but used no more cycles than the others has waited,
// for the graphics card or because Windows gave the processor to another program.
// Only in the editor; the game that is given to people does not contain it. CM_SLOW=1 measures, CM_SLOW=wait first waits until all models are built.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Unity.Profiling;
using UnityEngine;

namespace CM.World
{
    internal sealed class SlowPictures : MonoBehaviour
    {
        [DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")] static extern bool QueryThreadCycleTime(System.IntPtr thread, out ulong cycles);

        static readonly string[] Names = { "BehaviourUpdate", "LateBehaviourUpdate", "GC.Collect", "Gfx.ReadbackImage", "RenderLoop.ScheduleDraw", "Mesh.CreateMesh", "CreateGraphicsPipelineImpl" };
        const int Many = 300;
        struct Picture { public float Ms, Work; public float[] Parts; public int Sweeps; public long Garbage, Mine; public bool Warm; }
        /// Set by the world: true when the art store has built all models of the game (it does that on other threads while the game starts).
        public System.Func<bool> ArtIsReady; bool wasReady; ProfilerRecorder mine;
        readonly List<ProfilerRecorder> recorders = new List<ProfilerRecorder>(); ProfilerRecorder garbage;
        readonly Picture[] all = new Picture[Many]; int count, taken, swept; ulong last; float perMs;

        public static bool Wanted => !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("CM_SLOW"));

        /// The art store builds all models on other threads while the game starts. With CM_SLOW=wait the first picture waits for the end of that.
        public void Watch(CM.Contracts.IArt art)
        {
            if (!(art?.GetType().GetField("Warm")?.GetValue(art) is System.Threading.Tasks.Task task)) return;
            if (System.Environment.GetEnvironmentVariable("CM_SLOW") == "wait") { var clock = System.Diagnostics.Stopwatch.StartNew(); bool done = task.Wait(90000); Debug.Log($"CM SLOW waited {clock.Elapsed.TotalSeconds:0.0} s for the models, done: {done}"); }
            ArtIsReady = () => task.IsCompleted;
        }

        static ulong Cycles() { QueryThreadCycleTime(GetCurrentThread(), out ulong c); return c; }

        void OnEnable()
        {
            const ProfilerRecorderOptions how = ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached;
            foreach (string n in Names) recorders.Add(new ProfilerRecorder(n, 1, how));
            garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"); mine = new ProfilerRecorder("GC.Alloc", 1, how | ProfilerRecorderOptions.CollectOnlyOnCurrentThread); swept = System.GC.CollectionCount(0);
            for (int i = 0; i < Many; i++) all[i].Parts = new float[Names.Length];
            // how many cycles one millisecond of work has: the best of ten short loops, the one that was disturbed least
            for (int k = 0; k < 10; k++) { var clock = System.Diagnostics.Stopwatch.StartNew(); ulong c = Cycles(); while (clock.Elapsed.TotalMilliseconds < 2) { } perMs = Mathf.Max(perMs, (Cycles() - c) / (float)clock.Elapsed.TotalMilliseconds); }
            last = Cycles();
        }

        void OnDisable() { if (taken >= Many) Report(); foreach (var r in recorders) r.Dispose(); recorders.Clear(); garbage.Dispose(); mine.Dispose(); }

        // The recorders show the picture before this one, and so does unscaledDeltaTime.
        void Update()
        {
            ulong c = Cycles(); int now = System.GC.CollectionCount(0); ref var p = ref all[count];
            p.Ms = Time.unscaledDeltaTime * 1000; p.Work = (c - last) / perMs; p.Sweeps = now - swept; p.Garbage = garbage.LastValue; p.Mine = mine.Count > 0 ? mine.GetSample(0).Count : 0; p.Warm = ArtIsReady == null || ArtIsReady(); if (p.Warm && !wasReady) { wasReady = true; Debug.Log($"CM SLOW the art store is ready in picture {Time.frameCount}, {Time.realtimeSinceStartup:0.0} s"); } for (int i = 0; i < Names.Length; i++) p.Parts[i] = recorders[i].LastValue / 1e6f;
            last = c; swept = now; taken++; count = (count + 1) % Many;
        }

        void Report()
        {
            var fast = all.OrderBy(p => p.Ms).ToArray(); var s = new StringBuilder($"CM SLOW {Many} last pictures before the scene closed: groups from the fastest to the slowest. clock / work of the main thread / waiting, ms");
            foreach (var (name, from, to) in new[] { ("fastest half", 0, Many / 2), ("50 to 80 %", Many / 2, Many * 8 / 10), ("80 to 95 %", Many * 8 / 10, Many * 95 / 100), ("slowest 5 %", Many * 95 / 100, Many) })
            {
                var g = fast.Skip(from).Take(to - from).ToArray();
                s.Append($"\n   {name}: {g.Average(p => p.Ms):0.0} / {g.Average(p => p.Work):0.0} / {g.Average(p => p.Ms - p.Work):0.0}, sweeps {g.Sum(p => p.Sweeps)} in {g.Length}, garbage of all threads {g.Average(p => p.Garbage / 1024f):0} KB, allocations of the main thread {g.Average(p => p.Mine):0}, models still being built in {g.Count(p => !p.Warm)}");
                for (int i = 0; i < Names.Length; i++) s.Append($", {Names[i]} {g.Average(p => p.Parts[i]):0.0}");
            }
            Debug.Log(s.ToString());
        }
    }
}
#endif
