using System.Collections;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Data.Runes;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class ProjectileLifecycleTests : ProjectileFixture
    {
        [UnityTest]
        public IEnumerator ChildCollidersHitOnceAndPoolReusesSameShot()
        {
            Pool.Prewarm(1);
            var shot = Root.GetComponentInChildren<ProjectileDelivery>(true);
            Dummy.GetComponent<Collider>().enabled = false;
            Body("A", Dummy.transform.position, Dummy.transform);
            Body("B", Dummy.transform.position, Dummy.transform);
            Physics.SyncTransforms();
            var graph = Compile();
            Executor.Execute(graph, Cast);
            yield return Tick;
            Assert.Greater(shot.transform.position.z, 0f);
            yield return Drain();
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreSame(Dummy.gameObject, Dummy.Last.Target);
            Assert.Zero(Caster.Hits);

            Executor.Execute(graph, new CastContext(Dummy, Dummy.transform.position, Vector3.back));
            yield return Drain();
            Assert.AreEqual(1, Caster.Hits);
            Assert.AreSame(Dummy, Caster.Last.Source);
            Assert.AreEqual(Vector3.back, Caster.Last.Direction);
            Assert.AreEqual(1, Pool.CreatedCount);
        }

        [UnityTest]
        public IEnumerator ThinWallStopsFastShotBeforeTarget()
        {
            var wall = Body("Wall", Origin + Vector3.forward * 2);
            wall.transform.localScale = new Vector3(1, 1, 0.01f);
            Physics.SyncTransforms();
            Form.BaseSpeed = 1000;
            Executor.Execute(Compile(), Cast);
            yield return Drain();
            Assert.Zero(Dummy.Hits);
        }

        [UnityTest]
        public IEnumerator RangeAndSafetyTimeoutBoundMisses()
        {
            var graph = Compile();
            var miss = new CastContext(Caster, Origin, Vector3.right);
            foreach (float timeout in new[] { 30f, 0.15f })
            {
                Pool.Timeout = timeout;
                yield return Tick;
                float start = Time.fixedTime;
                Executor.Execute(graph, miss);
                for (int i = 0; Pool.ActiveCount != 0 && i < 250; i++) yield return Tick;
                Assert.Zero(Pool.ActiveCount);
                Assert.That(Time.fixedTime - start,
                    Is.EqualTo(Mathf.Min(2f, timeout)).Within(Time.fixedDeltaTime + 0.001f));
            }
            Assert.Zero(Dummy.Hits);
        }

        [Test]
        public void FailedHitCallbackAlwaysRetiresShot()
        {
            Dummy.OnHit += (_, _) => throw new System.InvalidOperationException("test");
            var graph = Compile();
            Assert.Throws<System.InvalidOperationException>(() =>
                Executor.Execute(graph, new CastContext(Caster, Dummy.transform.position, Vector3.forward)));
            Assert.Zero(Pool.ActiveCount);
            Assert.IsNull(Root.GetComponentInChildren<ProjectileDelivery>());
            Pool.Step(Time.fixedDeltaTime);
            Executor.Execute(graph, new CastContext(Caster, Origin, Vector3.right));
            Assert.AreEqual(1, Pool.CreatedCount);
            Pool.enabled = false;
            Assert.Zero(Pool.ActiveCount);
        }

        [Test]
        public void InvalidLaunchDoesNotRent()
        {
            var graph = Compile();
            var split = new EffectGraph(new DeliveryNode(DeliveryType.Projectile, 10, 20, 1, 0, 3),
                graph.Damages, null, null, graph.AggregateTags);
            Assert.Throws<System.NotSupportedException>(() => Executor.Execute(split, Cast));
            Assert.Throws<System.ArgumentException>(() =>
                Executor.Execute(graph, new CastContext(Caster, Origin, Vector3.zero)));
            Assert.Throws<System.ArgumentException>(() => Executor.Execute(null, Cast));
            Executor.Pool = null;
            Assert.Throws<System.InvalidOperationException>(() => Executor.Execute(graph, Cast));
            Assert.Zero(Pool.CreatedCount);
        }
    }
}
