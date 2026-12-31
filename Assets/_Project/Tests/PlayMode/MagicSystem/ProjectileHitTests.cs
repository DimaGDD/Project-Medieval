using System.Collections;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Statuses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class ProjectileHitTests : ProjectileFixture
    {
        [UnityTest]
        public IEnumerator FireHitCarriesContextAndBurnSurvivesReuse()
        {
            var controller = Dummy.gameObject.AddComponent<StatusController>();
            var graph = Compile(true);
            Executor.Execute(graph, Cast);
            yield return Drain();
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(10, Dummy.Last.BaseAmount);
            Assert.AreEqual(DamageType.Fire, Dummy.Last.Type);
            Assert.AreEqual(MagicTag.Fire | MagicTag.Projectile, Dummy.Last.Tags);
            Assert.AreEqual(Vector3.forward, Dummy.Last.Direction);
            Assert.AreSame(Caster, Dummy.Last.Source);
            Assert.AreEqual(1, controller.ActiveStatuses.Count);
            var status = controller.ActiveStatuses[0];
            Assert.AreSame(Burn, status.Definition);
            Assert.AreEqual(2, status.Stacks);
            Executor.Execute(graph, new CastContext(Dummy, Dummy.transform.position, Vector3.back));
            yield return Drain();
            Assert.AreEqual(1, Caster.Hits); // No StatusController on this target.
            Assert.AreSame(Caster, status.Source);
            Assert.AreEqual(1, Pool.CreatedCount);
        }

        [TestCase(5, true, false, false, true, 1)]
        [TestCase(0, true, false, false, true, 0)]
        [TestCase(5, false, true, false, true, 0)]
        [TestCase(10, false, false, true, true, 0)]
        [TestCase(10, false, false, false, false, 0)]
        public void InitialContactRespectsStatusRules(float damage, bool blocked, bool dodged,
            bool killed, bool burn, int expected)
        {
            var controller = Dummy.gameObject.AddComponent<StatusController>();
            Dummy.Result = new DamageResult { FinalDamage = damage, WasBlocked = blocked,
                WasDodged = dodged, Killed = killed };
            Executor.Execute(Compile(burn), new CastContext(Caster, Dummy.transform.position, Vector3.forward));
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(expected, controller.ActiveStatuses.Count);
            Assert.Zero(Pool.ActiveCount);
        }
    }
}
