using Game.Features.Core.Combat;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Surfaces;
using NUnit.Framework;
using UnityEngine;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class SurfaceAllocationTests : ProjectileFixture
    {
        [Test]
        public void ThousandTicksWithTenActiveDamageZones()
        {
            var def = ScriptableObject.CreateInstance<SurfaceDefinition>();
            var library = ScriptableObject.CreateInstance<SurfaceLibrary>();
            try
            {
                def.Id = "load";
                def.Kind = SurfaceKind.Dark;
                def.Lifetime = 200;
                def.TickInterval = 1;
                def.OnTickEffects = new[] { new SurfaceEffect { Action = SurfaceAction.Damage,
                    Amount = 1, Type = DamageType.Dark, Targets = Recipients.All } };
                library.Definitions = new[] { def };
                Vector3 p = Dummy.transform.position - .5f * Vector3.up;
                Body("floor", p - .5f * Vector3.up).transform.localScale = new Vector3(20, 1, 20);
                var manager = Root.AddComponent<SurfaceManager>();
                Assert.True(manager.Initialize(library));
                Physics.SyncTransforms();
                for (int i = 0; i < 10; i++)
                    Assert.True(manager.TryCreate(new SurfaceRequest(def.Id, p, Caster.gameObject, Caster), out _));
                Physics.SyncTransforms();
                var clock = Root.GetComponent<MagicTickManager>();
                clock.Advance(3);
                long before = manager.Ticks;
                int hits = Dummy.Hits;
                long begin = System.Diagnostics.Stopwatch.GetTimestamp();
                long allocated = System.GC.GetAllocatedBytesForCurrentThread();
                long max = 0;
                for (int i = 0; i < 1000; i++)
                {
                    long start = System.Diagnostics.Stopwatch.GetTimestamp();
                    clock.Advance(.1f);
                    max = System.Math.Max(max, System.Diagnostics.Stopwatch.GetTimestamp() - start);
                }
                long bytes = System.GC.GetAllocatedBytesForCurrentThread() - allocated;
                double ms = 1000d / System.Diagnostics.Stopwatch.Frequency;
                double mean = (System.Diagnostics.Stopwatch.GetTimestamp() - begin) * ms / 1000;
                Debug.Log($"Surface benchmark: {bytes} B / 1000 ticks, mean {mean:F4} ms, max {max * ms:F4} ms");
                Assert.AreEqual(10, manager.Count);
                Assert.AreEqual(1000, manager.Ticks - before);
                Assert.AreEqual(1000, Dummy.Hits - hits);
                if (!Application.isEditor) Assert.Zero(bytes);
                manager.ResetWorld();
            }
            finally
            {
                Object.Destroy(def);
                Object.Destroy(library);
            }
        }
    }
}
