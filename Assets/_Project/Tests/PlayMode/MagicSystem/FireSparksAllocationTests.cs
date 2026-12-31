using System.Collections;
using Game.Features.MagicSystem.Graph;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class FireSparksAllocationTests : FireSparksFixture
    {
        private ProfilerRecorder _gc;

        private int Sample(EffectGraph graph, bool lose, int waves = 17)
        {
            Center.gameObject.SetActive(true);
            Physics.SyncTransforms();
            _gc.Reset();
            _gc.Start();
            for (int i = 0; i < waves; i++) Executor.Execute(graph, Cast);
            int peak = Pool.ActiveCount;
            for (int i = 0; i < 80 && Pool.ActiveCount > 0; i++)
            {
                if (lose && i == 6) Center.Alive = false;
                Pool.Step(.02f);
                Physics.Simulate(.02f);
            }
            Pool.Step(.02f);
            _gc.Stop();
            int allocations = _gc.Count;
            Center.Alive = true;
            Assert.AreEqual(waves * 3, peak);
            Assert.Zero(Pool.ActiveCount);
            Assert.Zero(Pool.VolleyCount);
            Assert.Zero(Pool.OverflowCount);
            Assert.AreEqual(51, Pool.CreatedCount);
            return allocations;
        }

        [UnityTest]
        public IEnumerator SeventeenConcurrentCasts()
        {
            var b = AddTarget(-4, 6);
            var c = AddTarget(4, 6);
            var spread = Sparks(collisionRadius: 1);
            var focus = Sparks(true, collisionRadius: 1);
            var full = Sparks(true, true, collisionRadius: 1, burn: Burn);
            var mode = Physics.simulationMode;
            bool capture = !Application.isEditor && Debug.isDebugBuild && !Profiler.enabled &&
                !Profiler.enableBinaryLog && string.IsNullOrEmpty(Profiler.logFile);
            int normal = 0, shared = 0, lost = 0, empty = 0, burn = 0;
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC.Alloc", 4096,
                ProfilerRecorderOptions.CollectOnlyOnCurrentThread);
            try
            {
                System.GC.KeepAlive(new byte[1024]);
                _gc.Stop();
                Assert.Greater(_gc.Count, 0);
                Physics.simulationMode = SimulationMode.Script;
                Sample(spread, false);
                Sample(focus, true);
                if (capture)
                {
                    Profiler.logFile = System.IO.Path.Combine(Application.temporaryCachePath,
                        $"MagicStep8-{System.Guid.NewGuid():N}.raw");
                    Debug.Log($"Volley trace: {Profiler.logFile}");
                    Profiler.enableBinaryLog = true;
                    Profiler.enabled = true;
                    yield return null;
                }
                for (int i = 0; i < 3; i++)
                {
                    normal += Sample(spread, false);
                    shared += Sample(focus, false);
                    lost += Sample(spread, true) + Sample(focus, true);
                    yield return null;
                }
                b.gameObject.SetActive(false);
                c.gameObject.SetActive(false);
                Center.Alive = false;
                Center.GetComponent<Collider>().enabled = false;
                empty = Sample(spread, false);
                Center.GetComponent<Collider>().enabled = true;
                burn = Sample(full, false, 1);
                Assert.AreEqual(3, Status.GetStacks(Burn));
                yield return null;
            }
            finally
            {
                Physics.simulationMode = mode;
                _gc.Dispose();
                if (capture)
                {
                    Profiler.enabled = false;
                    Profiler.enableBinaryLog = false;
                    Profiler.logFile = "";
                }
            }
            Debug.Log($"Step 8 GC.Alloc events, 51 shots, editor={Application.isEditor}, " +
                $"spread={normal}, focus={shared}, reacquire={lost}, empty={empty}, first Burn (3 shots)={burn}");
            if (!Application.isEditor) Assert.Zero(normal + shared + lost + empty);
        }
    }
}
