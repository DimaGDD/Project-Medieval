using System.Collections;
using Game.Features.MagicSystem.Data.Runes;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class DeliveryLifecycleTests : ProjectileFixture, IAimSource
    {
        private MagicTickManager _clock;
        private Vector3 _aim;
        private DeliveryRegistry Registry => _clock.Deliveries;
        public bool TryGetRay(out Ray ray)
        {
            ray = new Ray(Origin, _aim);
            return true;
        }

        [SetUp]
        public void SetupDelivery()
        {
            _clock = Root.AddComponent<MagicTickManager>();
            Executor.World = _clock;
            Executor.Pool = null;
            Form.BaseRadius = 5;
            Form.BaseAbsorb = 40;
            Form.BaseImpulseForce = 5;
            Form.BaseDuration = 1;
            Fire.BaseDamage = 20;
        }

        private EffectGraph Graph(DeliveryType type)
        {
            Form.DeliveryType = type;
            return Compile();
        }

        [Test]
        public void BeamSweepsAcrossGapWallAndDeath()
        {
            _aim = Vector3.left;
            var beam = Executor.StartCast(Graph(DeliveryType.Beam), new CastContext(Caster, Origin, _aim, aim: this));
            _clock.Advance(.1f);
            Assert.True(beam.Active);
            _aim = Vector3.forward;
            _clock.Advance(.1f);
            Assert.AreEqual(2, Dummy.Last.BaseAmount);
            var wall = Body("Wall", Origin + Vector3.forward * 2);
            var other = Body("Other", Origin + Vector3.right * 4).AddComponent<ProjectileTestDummy>();
            Physics.SyncTransforms();
            _clock.Advance(.1f);
            Assert.AreEqual(1, Dummy.Hits);
            wall.SetActive(false);
            _aim = Vector3.right;
            _clock.Advance(.1f);
            Assert.AreEqual(1, other.Hits);
            Caster.IsDead = true;
            _clock.Advance(.1f);
            Assert.False(beam.Active);
            Assert.Zero(Registry.ActiveCount);
        }

        [Test]
        public void AuraFollowsAndOldHandleCannotCancelReusedSlot()
        {
            var graph = Graph(DeliveryType.Aura);
            for (int i = 0; i < 22; i++) Body("Child", Dummy.transform.position, Dummy.transform);
            Physics.SyncTransforms();
            var old = Executor.StartCast(graph, Cast);
            _clock.Advance(.3f);
            Assert.AreEqual(3, Dummy.Hits);
            Caster.transform.position += Vector3.left * 10;
            _clock.Advance(.1f);
            Assert.AreEqual(3, Dummy.Hits);
            old.Cancel();
            Caster.transform.position = Origin;
            var current = Executor.StartCast(graph, Cast);
            old.Cancel();
            Assert.True(current.Active);
            Assert.AreEqual(1, Registry.CreatedCount);
            Dummy.OnHit += (_, _) => current.Cancel();
            _clock.Advance(.3f);
            Assert.AreEqual(4, Dummy.Hits);
            Assert.Zero(Registry.ActiveCount);
        }

        [Test]
        public void ZoneKeepsCenterAndProratesLastTick()
        {
            var floor = Body("Floor", Dummy.transform.position - Vector3.up);
            floor.layer = 7;
            Executor.Ground = 1 << 7;
            Physics.SyncTransforms();
            Form.BaseDuration = .25f;
            float total = 0;
            Dummy.OnHit += (hit, _) => total += hit.BaseAmount;
            var zone = Executor.StartCast(Graph(DeliveryType.Zone),
                new CastContext(Caster, Dummy.transform.position + Vector3.up * 3, Vector3.down));
            var center = zone.Center;
            Caster.transform.position += Vector3.right * 10;
            _clock.Advance(.2f);
            Assert.AreEqual(center, zone.Center);
            _clock.Advance(.2f);
            Assert.AreEqual(5, total, .001f);
            Assert.Zero(Registry.ActiveCount);
        }

        [UnityTest]
        public IEnumerator ImpulseIsImmediateMaskedAndDoesNotRepeat()
        {
            var body = Dummy.gameObject.AddComponent<Rigidbody>();
            body.useGravity = false;
            Body("Child", Dummy.transform.position, Dummy.transform);
            var other = Body("Static", Origin + Vector3.left * 3).AddComponent<ProjectileTestDummy>();
            var excluded = Body("Excluded", Origin + Vector3.right * 3).AddComponent<ProjectileTestDummy>();
            excluded.gameObject.layer = 7;
            Executor.Targets = 1;
            Physics.SyncTransforms();
            Executor.StartCast(Graph(DeliveryType.Impulse), Cast);
            Assert.Zero(Registry.ActiveCount);
            yield return Tick;
            yield return Tick;
            Assert.Greater(body.linearVelocity.z, 0);
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(1, other.Hits);
            Assert.Zero(excluded.Hits);
            Assert.Zero(Caster.Hits);
        }

        [Test]
        public void ShieldReplacesEvenWeakerAndExpiresOnce()
        {
            var old = Executor.StartCast(Graph(DeliveryType.Shield), Cast);
            var shield = Caster.GetComponent<ShieldReceiver>();
            Assert.Zero(shield.Absorb(10));
            _clock.Advance(.7f);
            Form.BaseAbsorb = 25;
            var current = Executor.StartCast(Graph(DeliveryType.Shield), Cast);
            Assert.False(old.Active);
            _clock.Advance(.3f);
            Assert.AreEqual(25, shield.RemainingAbsorb);
            Assert.AreEqual(.7f, current.Remaining, .001f);
            Assert.AreEqual(5, shield.Absorb(30));
            Assert.False(current.Active);
            Executor.StartCast(Graph(DeliveryType.Shield), Cast);
            Assert.Zero(shield.Absorb(25));
            Assert.Zero(Registry.ActiveCount);
            Executor.StartCast(Graph(DeliveryType.Shield), Cast);
            _clock.Advance(1);
            Assert.Zero(shield.RemainingAbsorb);
            Assert.Zero(Registry.ActiveCount);
        }

        [TestCase(25)]
        [TestCase(100)]
        public void ZonePoolGrowsAndReusesWithoutEviction(int n)
        {
            var floor = Body("Floor", Origin - Vector3.up * 2);
            floor.layer = 7;
            Executor.Ground = 1 << 7;
            Physics.SyncTransforms();
            Form.BaseDuration = 3;
            var graph = Graph(DeliveryType.Zone);
            var cast = new CastContext(Caster, Origin, Vector3.down);
            var second = new CastContext(Dummy, Origin, Vector3.down);
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < n; i++) Executor.StartCast(graph, i < 25 ? cast : second);
                Assert.AreEqual(n, Registry.ActiveCount);
                Assert.AreEqual(n, Registry.CreatedCount);
                _clock.Advance(.5f);
                long before = System.GC.GetAllocatedBytesForCurrentThread();
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                _clock.Advance(2);
                long elapsed = System.Diagnostics.Stopwatch.GetTimestamp() - start;
                long bytes = System.GC.GetAllocatedBytesForCurrentThread() - before;
                Debug.Log($"Zones={n} pass={pass} bytes={bytes} ms/tick={elapsed * 50d / System.Diagnostics.Stopwatch.Frequency:F4}");
                Assert.Zero(bytes);
                _clock.Advance(.5f);
                Assert.Zero(Registry.ActiveCount);
                Assert.AreEqual((pass + 1) * (n - 25) * 30, Caster.Hits);
            }
        }
    }
}
