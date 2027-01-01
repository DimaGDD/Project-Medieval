using System.Collections;
using Game.Features.Core.Combat;
using Game.Features.Core.Tags;
using Game.Features.MagicSystem.Execution;
using Game.Features.MagicSystem.Graph;
using Game.Features.MagicSystem.Reactions;
using Game.Features.MagicSystem.Statuses;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Game.Features.MagicSystem.PlayMode.Tests
{
    public sealed class ReactionTests : FireSparksFixture, ISurfaceRequestSink
    {
        private ReactionRuleLibrary _library;
        private ReactionRule _rule;
        private ReactionReceiver _receiver;
        private StatusDefinition _wet, _blind, _bleed;
        private int _steam;
        private SurfaceRequest _last;

        public void Request(in SurfaceRequest request)
        {
            _steam++;
            _last = request;
        }

        private static StatusDefinition Make(string id, MagicTag tags)
        {
            var def = ScriptableObject.CreateInstance<StatusDefinition>();
            def.Id = id;
            def.Tags = tags;
            return def;
        }

        private ReactionReceiver Attach(GameObject obj)
        {
            var receiver = obj.AddComponent<ReactionReceiver>();
            receiver.Library = _library;
            receiver.Surfaces = this;
            return receiver;
        }

        [SetUp]
        public void SetupReactions()
        {
            _steam = 0;
            Burn.Tags = MagicTag.Fire | MagicTag.Burn;
            _wet = Make("wet", MagicTag.Wet);
            _blind = Make("blind", MagicTag.Blind);
            _bleed = Make("bleed", MagicTag.Bleed);
            _rule = ScriptableObject.CreateInstance<ReactionRule>();
            _rule.Id = "steam";
            _rule.RequiredTagA = MagicTag.Fire;
            _rule.RequiredTagB = MagicTag.Wet;
            _rule.Outcomes = new[]
            {
                new ReactionOutcome { Action = ReactionAction.SuppressStatus, Status = Burn, Repeat = RepeatPolicy.Always },
                new ReactionOutcome { Action = ReactionAction.RemoveStatus, Status = Burn, Repeat = RepeatPolicy.Always },
                new ReactionOutcome { Action = ReactionAction.RemoveStatus, Status = _wet, Repeat = RepeatPolicy.Always },
                new ReactionOutcome { Action = ReactionAction.CreateSurface, ResourceId = "Steam" },
                new ReactionOutcome { Action = ReactionAction.AddStatus, Status = _blind, Duration = 3 }
            };
            _library = ScriptableObject.CreateInstance<ReactionRuleLibrary>();
            _library.Rules = new[] { _rule };
            Assert.True(_library.Rebuild());
            _receiver = Attach(Dummy.gameObject);
        }

        [TearDown]
        public void ReleaseReactions()
        {
            Object.Destroy(_library);
            Object.Destroy(_rule);
            Object.Destroy(_wet);
            Object.Destroy(_blind);
            Object.Destroy(_bleed);
        }

        private void Hit(EffectGraph graph) => ProjectileHitResolver.Resolve(Dummy.GetComponent<Collider>(),
            Dummy.transform.position, Vector3.back, Vector3.forward, graph, Cast);

        [UnityTest]
        public IEnumerator LiveProjectileConsumesWetAndBlindExpires()
        {
            Status.ApplyStatus(_wet, Caster);
            Executor.Execute(Sparks(status: true, count: 1, burn: Burn), Cast);
            yield return Drain();
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(24, Dummy.Last.BaseAmount);
            Assert.AreEqual(1, _steam);
            Assert.AreEqual("Steam", _last.Id);
            Assert.AreEqual(Dummy.transform.position, _last.Position);
            Assert.AreSame(Caster.gameObject, _last.Source);
            Assert.False(Status.HasStatus(Burn));
            Assert.False(Status.HasStatus(_wet));
            Assert.True(Status.HasStatus(_blind));
            Status.Tick(3);
            Assert.False(Status.HasStatus(_blind));
        }

        [TestCase(1)]
        [TestCase(3)]
        public void ExtinguishesAllStacks(int stacks)
        {
            Status.ApplyStatus(Burn, Caster, stacks);
            Status.ApplyStatus(_wet, Caster);
            Assert.Zero(Status.GetStacks(Burn));
            Assert.False(Status.HasStatus(_wet));
            Assert.AreEqual(1, _steam);
            Status.Tick(2.9f);
            Assert.True(Status.HasStatus(_blind));
            Assert.Zero(Dummy.Hits);
            Status.Tick(.11f);
            Assert.False(Status.HasStatus(_blind));
        }

        [Test]
        public void OnlyBurnIsFilteredAndCooldownKeepsProtection()
        {
            var basic = Compile(true);
            var graph = new EffectGraph(basic.Delivery, basic.Damages,
                new[] { new StatusNode(Burn, 1), new StatusNode(_bleed, 1) }, basic.Modifiers, basic.AggregateTags);
            Status.ApplyStatus(_wet, Caster);
            Hit(graph);
            Assert.True(Status.HasStatus(_bleed));
            Assert.False(Status.HasStatus(Burn));
            Status.Tick(.05f);
            Status.ApplyStatus(_wet, Caster);
            Hit(graph);
            Assert.False(Status.HasStatus(_wet));
            Assert.False(Status.HasStatus(Burn));
            Assert.AreEqual(1, _steam);
            foreach (var active in Status.ActiveStatuses)
                if (active.Definition == _blind) Assert.AreEqual(2.95f, active.RemainingTime, .001f);
            Hit(graph);
            Assert.True(Status.HasStatus(Burn));
            var other = AddTarget(3, 5).gameObject;
            Attach(other);
            var statuses = other.GetComponent<StatusController>();
            statuses.ApplyStatus(Burn, Caster);
            statuses.ApplyStatus(_wet, Caster);
            Assert.AreEqual(2, _steam);
        }

        [Test]
        public void TickCanRemoveItselfWithoutSkippingNeighbour()
        {
            _receiver.enabled = false;
            Status.ApplyStatus(Burn, Caster);
            Status.ApplyStatus(_wet, Caster);
            Status.ApplyStatus(_bleed, Caster);
            _receiver.enabled = true;
            Status.Tick(1.5f);
            Assert.AreEqual(1, Dummy.Hits);
            Assert.AreEqual(1, _steam);
            Assert.False(Status.HasStatus(Burn));
            Assert.AreEqual(1.5f, Status.ActiveStatuses[0].RemainingTime);
            Assert.AreEqual(3f, Status.ActiveStatuses[1].RemainingTime);
        }

        [Test]
        public void HigherPriorityWinsAcrossPairsEvenDuringCooldown()
        {
            var alternative = ScriptableObject.CreateInstance<ReactionRule>();
            try
            {
                alternative.Id = "alternative";
                alternative.RequiredTagA = MagicTag.Projectile;
                alternative.RequiredTagB = MagicTag.Wet;
                alternative.Priority = ReactionPriority.Status;
                alternative.Outcomes = new[] { new ReactionOutcome { Action = ReactionAction.AddStatus, Status = _bleed } };
                _library.Rules = new[] { alternative, _rule };
                Assert.True(_library.Rebuild());
                var graph = Compile(true);
                for (int i = 0; i < 2; i++)
                {
                    Status.ApplyStatus(_wet, Caster);
                    Hit(graph);
                    Assert.False(Status.HasStatus(_bleed));
                    Assert.False(Status.HasStatus(_wet));
                    Assert.False(Status.HasStatus(Burn));
                }
                Assert.AreEqual(1, _steam);
                Assert.True(Status.HasStatus(_blind));
            }
            finally { Object.Destroy(alternative); }
        }

        [Test]
        public void SameInstanceCannotReactWithItself()
        {
            _wet.Tags |= MagicTag.Fire;
            Status.ApplyStatus(_wet, Caster);
            Status.ApplyStatus(_wet, Caster);
            Assert.Zero(_steam);
            Assert.True(Status.HasStatus(_wet));
        }

        [Test]
        public void RecursiveDamageAndStatusCannotRetriggerSameRule()
        {
            _rule.CooldownPerTarget = 0;
            _rule.Outcomes = new[] {
                new ReactionOutcome { Action = ReactionAction.DealDamage, Damage = 2, DamageTags = MagicTag.Fire },
                new ReactionOutcome { Action = ReactionAction.AddStatus, Status = Burn },
                new ReactionOutcome { Action = ReactionAction.CreateSurface, ResourceId = "Steam" }
            };
            Status.ApplyStatus(_wet, Caster);
            Hit(Compile());
            Assert.AreEqual(2, Dummy.Hits);
            Assert.AreEqual(1, _steam);
            Assert.True(Status.HasStatus(Burn));
        }

        [Test]
        public void PooledTargetStartsFreshAndDodgesDoNotReact()
        {
            var graph = Compile(true);
            Status.ApplyStatus(_wet, Caster);
            Dummy.Result.WasDodged = true;
            Hit(graph);
            Assert.Zero(_steam);
            Dummy.Result.WasDodged = false;
            Hit(graph);
            Dummy.gameObject.SetActive(false);
            Dummy.gameObject.SetActive(true);
            Status.ApplyStatus(_wet, Caster);
            Hit(graph);
            Assert.AreEqual(2, _steam);
        }

        [Test]
        public void WarmRepeatedHitsDoNotAllocate()
        {
            // Retain Wet to measure the hit path without creating new StatusInstance objects.
            _rule.Outcomes = new[] { _rule.Outcomes[0], _rule.Outcomes[3] };
            var graph = Compile(true);
            Status.ApplyStatus(_wet, Caster);
            for (int i = 0; i < 10; i++) Hit(graph);
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) Hit(graph);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.AreEqual(1, _steam);
            Assert.Zero(bytes);
        }

        [Test]
        public void WarmFilterDoesNotAllocate()
        {
            for (int i = 0; i < 10; i++) { using var f = HitStatusFilter.Rent(); f.Suppress("burn"); }
            long start = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) { using var f = HitStatusFilter.Rent(); f.Suppress("burn"); }
            long bytes = System.GC.GetAllocatedBytesForCurrentThread() - start;
            Assert.Zero(bytes);
        }
    }
}
