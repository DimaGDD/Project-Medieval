using System.Collections;
using Unity.Profiling;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Statuses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class ProjectileAllocationTests : ProjectileFixture
    {
        private const int Size = 50;
        private ProfilerRecorder _allocations;

        [UnityTest]
        public IEnumerator LiveVolleyHitsAndRecyclesAllShots()
        {
            Pool.Prewarm(Size);
            var graph = Compile();
            for (int wave = 0; wave < 2; wave++)
            {
                for (int i = 0; i < Size; i++) Executor.Execute(graph, Cast);
                Assert.AreEqual(Size, Pool.ActiveCount);
                yield return Drain();
                Assert.AreEqual(Size, Pool.CreatedCount);
                Assert.AreEqual(Size * (wave + 1), Dummy.Hits);
            }
        }

        // Synchronous samples exclude test-runner allocations between frames.
        private int Measure(EffectGraph graph, CastContext cast, int count)
        {
            const float dt = 0.02f;
            int previous = Dummy.Hits;
            _allocations.Reset();
            _allocations.Start();
            for (int i = 0; i < count; i++) Executor.Execute(graph, cast);
            int peak = Pool.ActiveCount;
            for (int i = 0; i < 110 && Pool.ActiveCount > 0; i++)
            {
                Pool.Step(dt);
                Physics.Simulate(dt);
            }
            Pool.Step(dt); // flush deferred releases
            _allocations.Stop();
            int allocations = _allocations.Count;
            Assert.AreEqual(count, peak);
            Assert.AreEqual(cast.Direction.z > 0 ? count : 0, Dummy.Hits - previous);
            Assert.Zero(Pool.ActiveCount);
            Assert.Zero(Pool.OverflowCount);
            Assert.AreEqual(Size, Pool.CreatedCount);
            return allocations;
        }

        [UnityTest]
        public IEnumerator ProfileWarmedVolleys()
        {
            var graph = Compile();
            var burn = Compile(true);
            var miss = new CastContext(Caster, Origin, Vector3.right);
            Pool.Prewarm(Size);
            var mode = Physics.simulationMode;
            int hits = 0, misses = 0, firstBurn = 0;
            bool capture = !Application.isEditor && Debug.isDebugBuild && !Profiler.enabled &&
                !Profiler.enableBinaryLog && string.IsNullOrEmpty(Profiler.logFile);
            bool profiling = false;
            _allocations = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc", 4096,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            try
            {
                System.GC.KeepAlive(new byte[1024]);
                _allocations.Stop();
                Assert.Greater(_allocations.Count, 0, "GC.Alloc did not detect the control allocation");
                Physics.simulationMode = SimulationMode.Script;
                Measure(graph, Cast, Size);
                Measure(graph, miss, Size);
                if (capture)
                {
                    Profiler.logFile = System.IO.Path.Combine(Application.temporaryCachePath,
                        $"MagicStep7-{System.Guid.NewGuid():N}.raw");
                    Debug.Log($"Magic trace: {Profiler.logFile}");
                    Profiler.enableBinaryLog = true;
                    Profiler.enabled = true;
                    yield return null;
                }
                profiling = Profiler.enabled;
                for (int i = 0; i < 3; i++)
                {
                    hits += Measure(graph, Cast, Size);
                    misses += Measure(graph, miss, Size);
                    yield return null;
                }
                var target = Dummy.gameObject.AddComponent<StatusController>();
                firstBurn = Measure(burn, Cast, 1);
                Assert.AreEqual(1, target.ActiveStatuses.Count);
                yield return null;
            }
            finally
            {
                Physics.simulationMode = mode;
                _allocations.Dispose();
                if (capture)
                {
                    Profiler.enabled = false;
                    Profiler.enableBinaryLog = false;
                    Profiler.logFile = "";
                }
            }

            Debug.Log($"Magic profile {Application.unityVersion}, editor={Application.isEditor}, " +
                $"development={Debug.isDebugBuild}, profiler={profiling}, GC.Alloc events: " +
                $"3x50 hits={hits}, 3x50 misses={misses}, one hit with first Burn={firstBurn}");
            if (!Application.isEditor)
            {
                Assert.Zero(hits, "Warmed hits");
                Assert.Zero(misses, "Warmed misses");
            }
        }
    }
}
